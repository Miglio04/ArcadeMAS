using System;
using System.Diagnostics;
using System.IO;
using UnityEngine;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using Unity.VisualScripting;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using JaCa_Unity.Core.Types;
using UnityEngine.SceneManagement;
using WebSocketSharp;
using Debug = UnityEngine.Debug;


/// <summary>
/// Link between the scene and JaCaMo: writes the .jcm file from the agents and artifacts of the scene, starts
/// their WebSocket servers, builds the JSON messages sent by the bodies to the minds and would start JaCaMo
/// (RunJaCaMoApp, disabled for now).
/// </summary>
class UnityJacamoIntegrationUtil : MonoBehaviour
{

	private static string _jcmFilePath;
	private static string[] _fileLines;
	private static Process _jacamoProcess;

	// File in the mind folder that names the .jcm file written at the last Play, relative to mind. The run task
	// of mind/build.gradle reads it, so `./gradlew run` starts the system of the scene played last.
	private const string CurrentJcmFileName = "current-jcm.txt";

	// Rewrites the .jcm file of the scene (ResolveJcmFilePath): agents, ChatBDI user agent (if chatBDI),
	// workspace with the artifacts, and the asl-path. Keeps the mas name and the workspace name of the old file,
	// if there is one. Then names the file in mind/current-jcm.txt for JaCaMo.
	public static void ConfigureJcmFile(GameObject[] avatars, GameObject[] envArtifacts, bool chatBDI)
	{
		// Finds the ChatBDIConfigurator of the scene
		ChatBDIConfigurator chatBDIConfigurator = FindObjectOfType<ChatBDIConfigurator>();
		if (chatBDI && chatBDIConfigurator == null)
		{
			Debug.LogError("ChatBDIConfigurator not found in the scene. " +
			               "Cannot configure the 'user' agent in the JCM file.");
			return;
		}

		var envManagerObject = envArtifacts.FirstOrDefault(envArtifact => 
			envArtifact.GetComponent<EnvironmentManagerArtifact>() != null);

		if (envManagerObject == null)
			Debug.LogError("No GameObject with EnvManager component found in envArtifacts");

		_jcmFilePath = ResolveJcmFilePath(envManagerObject != null
			? envManagerObject.GetComponent<EnvironmentManagerArtifact>()
			: null);

		// A new .jcm file starts empty: mas name from the file name, workspace ws
		var jcmContent = File.Exists(_jcmFilePath) ? File.ReadAllText(_jcmFilePath) : "";

		// get the mas name
		var masName = ExtractMasName(jcmContent);
		var workspaceContent = ConfigureEnvironmentArtifacts(envArtifacts, jcmContent, out var workspaceName);
		var agentsContent = GenerateAgentsContent(avatars, workspaceName); // goes before the 'user' agent

		// Definition of the 'user' agent, from the configurator
		string userJcmContent = "";
		if (chatBDI)
			userJcmContent = chatBDIConfigurator.JcmUserAgentConfiguration;


		if (File.Exists(_jcmFilePath))
			File.Delete(_jcmFilePath);
		else
			Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(_jcmFilePath)));

		// Create the new JCM file content (asl-path must come after the agents and the workspace)
		var newJcmContent = $"mas {masName} {{\n{agentsContent}{userJcmContent}\n\n\t{workspaceContent}\n\tasl-path: {AslPath}\n}}\n";
		// Write the new content to the JCM file. Note: agentsContent goes before userJcmContent.
		File.WriteAllText(_jcmFilePath, newJcmContent);

		WriteCurrentJcm(_jcmFilePath);
	}

	// .jcm file of the scene: the Jcm File Path of the envManager (relative to the Unity project folder), or
	// mind/<scene name>.jcm when it is empty or the scene has no envManager.
	private static string ResolveJcmFilePath(EnvironmentManagerArtifact envManager)
	{
		if (envManager != null && !string.IsNullOrWhiteSpace(envManager.jcmFilePath))
			return envManager.jcmFilePath;

		// Characters that can't go in a file name or in the mas name become _
		var fileName = Regex.Replace(SceneManager.GetActiveScene().name, @"\W", "_") + ".jcm";
		var jcmFilePath = Path.Combine(GetJacamoPath(Application.dataPath), fileName);
		Debug.Log($"[UnityJacamoIntegrationUtil] Jcm File Path is empty: the scene uses {jcmFilePath}");
		return jcmFilePath;
	}

	// Names the .jcm file in mind/current-jcm.txt, relative to mind (absolute if it is outside mind), so that
	// `./gradlew run` without -Pjcm starts this system.
	private static void WriteCurrentJcm(string jcmFilePath)
	{
		var mindPath = GetJacamoPath(Application.dataPath);
		var fullPath = Path.GetFullPath(jcmFilePath);
		var jcmPath = Path.GetRelativePath(mindPath, fullPath);
		if (jcmPath.StartsWith("..") || Path.IsPathRooted(jcmPath))
			jcmPath = fullPath;
		jcmPath = jcmPath.Replace('\\', '/'); // Gradle accepts / on every system

		File.WriteAllText(Path.Combine(mindPath, CurrentJcmFileName), jcmPath + "\n");
		Debug.Log($"[UnityJacamoIntegrationUtil] Wrote {jcmPath}: start JaCaMo from the mind folder with ./gradlew run");
	}

	// Definitions of all the agents; agents of type None are skipped with an error.
	private static object GenerateAgentsContent(GameObject[] avatars, string workspaceName)
	{
		if (avatars == null || avatars.Length == 0)
			return "";

		var agentsContent = "";
		foreach (var avatar in avatars)
		{
			var avatarScript = avatar.GetComponent<AgentAvatar>();
			if (avatarScript.AgentType.IsNullOrEmpty())
			{
				Debug.LogError("[UnityJacamoIntegrationUtil] Agent " + avatar.name + " is of type None");
				continue;
			}
			agentsContent += BuildAgentDefinition(avatar, avatarScript, workspaceName);
		}

		return agentsContent;
	}

	// Folders where JaCaMo looks for the .asl files, relative to mind: the project folder, the agents of
	// the examples and case studies (src/agt) and the library agents (src/jacaunity/agt). Written in
	// every .jcm, because asl-path replaces the default folders of JaCaMo instead of adding to them.
	private const string AslPath = "., src/agt, src/jacaunity/agt";

	// Folder of mind/src/agt where the .asl files of the agents are generated.
	private const string GeneratedAgentsFolder = "generatedFiles";

	// .asl file of an agent, relative to mind/src/agt: generatedFiles/<movement><Type>.asl
	// (topologicalPlayer.asl with TopologicalMovement, directPlayer.asl with the other models).
	// When it does not exist it is created: it includes the agent (<type>.asl) and its movement plans
	// (<movement>Movement.asl), both searched in mind/src/agt and mind/src/jacaunity/agt.
	// The explorer is a special agent and uses its own file (libraryAgents/explorer.asl).
	// If mind/src or one of the needed files is not found, <type>.asl is used.
	private static string ResolveAgentAslFile(GameObject avatar, AgentAvatar avatarScript)
	{
		var type = avatarScript.AgentType.ToString();
		var agentFileName = type.ToLower() + ".asl";

		var srcRoot = JavaArtifactLocator.JavaSourceRoot;
		if (srcRoot == null)
			return agentFileName;
		// Both folders are in the asl-path: the .asl files are written relative to them
		var agtFolder = Path.Combine(srcRoot, "agt");
		var aslFolders = new[] { agtFolder, Path.Combine(srcRoot, "jacaunity", "agt") };

		// The explorer has its own navigation plans: the movement plans would duplicate them, and
		// their initial goal !start would run its start plan twice
		if (avatarScript.AgentType.Equals(AgentTypes.Explorer))
		{
			var explorerFile = FindAslFile(aslFolders, agentFileName);
			if (explorerFile != null)
				return explorerFile;
			Debug.LogError($"[UnityJacamoIntegrationUtil] {agentFileName} not found in {string.Join(", ", aslFolders)}");
			return agentFileName;
		}

		var prefix = avatar.GetComponent<MovementModel>() is TopologicalMovement ? "topological" : "direct";
		var movementFileName = prefix + "Movement.asl";
		var generatedFile = GeneratedAgentsFolder + "/" + prefix + type + ".asl";
		var generatedPath = Path.Combine(agtFolder, generatedFile);
		if (File.Exists(generatedPath))
			return generatedFile;

		var agentFile = FindAslFile(aslFolders, agentFileName);
		var movementFile = FindAslFile(aslFolders, movementFileName);
		if (agentFile == null || movementFile == null)
		{
			// No file is written: it would stay there, broken, for the next runs
			Debug.LogError($"[UnityJacamoIntegrationUtil] Cannot create {generatedFile} for {avatar.name}: " +
			               $"{(agentFile == null ? agentFileName : movementFileName)} not found in {string.Join(", ", aslFolders)}");
			return agentFileName;
		}

		// Include paths relative to the asl-path folders: Jason does not resolve paths with "../"
		Directory.CreateDirectory(Path.GetDirectoryName(generatedPath)!);
		var agentContent = $"{{ include(\"{agentFile}\") }}\n" +
		                   $"{{ include(\"{movementFile}\") }}\n";
		File.WriteAllText(generatedPath, agentContent);
		Debug.Log($"[UnityJacamoIntegrationUtil] Created {generatedPath}");

		return generatedFile;
	}

	// Path of the .asl file named fileName (any case) in the first of aslFolders that has it (also in
	// their subfolders, the generated files excluded), relative to that folder and with "/" also on
	// Windows; null if there is none.
	// e.g. explorer.asl is in .../mind/src/jacaunity/agt/libraryAgents: "libraryAgents/explorer.asl"
	private static string FindAslFile(string[] aslFolders, string fileName)
	{
		foreach (var folder in aslFolders.Where(Directory.Exists))
		{
			var file = Directory.GetFiles(folder, "*.asl", SearchOption.AllDirectories)
				.Select(path => Path.GetRelativePath(folder, path).Replace('\\', '/'))
				.Where(path => !path.StartsWith(GeneratedAgentsFolder + "/"))
				.FirstOrDefault(path => string.Equals(Path.GetFileName(path), fileName, StringComparison.OrdinalIgnoreCase));
			if (file != null)
				return file;
		}
		return null;
	}

	// Definition of one agent: source .asl (ResolveAgentAslFile), class jacaunity.vesna.VesnaAgent, beliefs
	// address and port of its WebSocket server plus the beliefs of its AgentBeliefs, goals, workspace and
	// focused artifacts.
	private static string BuildAgentDefinition(GameObject avatar, AgentAvatar avatarScript, string workspaceName)
	{
		const string agentClass = "jacaunity.vesna.VesnaAgent";
		const string localhost = "localhost";
		const string tabIndent = "\t\t";
		const string doubleTabIndent = "\t\t\t";
    
		var agentDef = $"\tagent {avatar.name}:{ResolveAgentAslFile(avatar, avatarScript)} {{\n";
    
		// CLASS
		agentDef += $"{tabIndent}ag-class: {agentClass}\n";
    
		// BELIEFS
		agentDef += $"{tabIndent}beliefs: address( {localhost} )\n";
		agentDef += $"{doubleTabIndent}port( {avatarScript.port} )\n";
		agentDef += $"{doubleTabIndent}{avatarScript.AgentBeliefs.GetBeliefsAsLiterals()}\n";
    
		// GOALS
		if (avatarScript.Goals != null)
			agentDef += $"{tabIndent}goals:\t{string.Join(", ", avatarScript.Goals.Select(goal => goal.ToString().ToLower()))}\n";
    
		// WORKSPACE
		agentDef += $"{tabIndent}join: {workspaceName}\n";
    
		// FOCUS
		agentDef += BuildFocusSection(avatarScript.FocusedArtifacts, workspaceName, tabIndent, doubleTabIndent);
    
		agentDef += "\n\t}\n\n";
		return agentDef;
	}
	
	// focus: line with the artifacts the agent observes, named <workspace>.<artifact with a lowercase first
	// letter>.
	private static string BuildFocusSection(GameObject[] focusedArtifacts, string workspaceName, string tabIndent, string doubleTabIndent)
	{
		if (focusedArtifacts == null || focusedArtifacts.Length == 0)
			return "";
        
		var focusSection = $"{tabIndent}focus: ";
		foreach (GameObject artifact in focusedArtifacts)
		{
			focusSection += $"{workspaceName}.{artifact.name.FirstCharacterToLower()}\n";
			focusSection += doubleTabIndent;
		}
		return focusSection;
	}

	// Name of the mas in the old .jcm file, or the file name if there is none. The file name is turned into
	// an atom (lowercase first letter, only letters, digits and _): JaCaMo reads GamingRoom as a variable.
	private static string ExtractMasName(string jcmContent)
	{
		var masName = Regex.Replace(Path.GetFileNameWithoutExtension(_jcmFilePath), @"\W", "_");
		masName = char.IsLetter(masName.FirstOrDefault())
			? char.ToLowerInvariant(masName[0]) + masName.Substring(1)
			: "mas_" + masName;
		var regex = new Regex(@"mas\s+(\w+)\s*\{([\s\S]*?)\}", RegexOptions.Multiline);
		var match = regex.Match(jcmContent);
		
		// If the mas name is found in the JCM content, use it; otherwise, use the file name
		if (match.Success)
			masName = match.Groups[1].Value;
		
		return masName;
	}

	// Workspace with one artifact line per object tagged Artifact: name with a lowercase first letter, Java
	// class (ResolveArtifactClass), name and port, and the JSON properties of the artifact if any. The workspace
	// name is taken from the old file (default ws).
	private static string ConfigureEnvironmentArtifacts(GameObject[] envArtifacts, string jcmContent, out string workspaceName)
	{
		var regex = new Regex(@"workspace\s+(\w+)\s*\{([\s\S]*?)\}", RegexOptions.Multiline);
		var match = regex.Match(jcmContent);

		workspaceName = "ws"; // default workspace name
		if (match.Success)
			workspaceName = match.Groups[1].Value;
		var updatedContent = "";
		
		foreach (var currentArtifact in envArtifacts)
		{
			var script = currentArtifact.GetComponent<Artifact>();
			
			print($"Analyze {currentArtifact.name} of type {script.ArtifactType}");
			
			string artifactClass = ResolveArtifactClass(script);
			var artifact = "\t\t" + $@"artifact {currentArtifact.name.FirstCharacterToLower()}: {artifactClass}(" + "\"" + currentArtifact.name + "\", " + script.Port;
			
			if (string.IsNullOrEmpty(script.Port)) // If the port is not set, there are no arguments
				artifact = "\t\t" + $@"artifact {currentArtifact.name.FirstCharacterToLower()}: {artifactClass}(";
			
			// If the artifact has properties, add them
			if (!script.ArtifactProperties.IsNullOrEmpty())
			{
				artifact += $@", ""{script.ArtifactProperties}"")";
			}
			else
				artifact += ")";
			
			artifact += "\n";
			updatedContent += artifact;
		}
		return $"workspace {workspaceName} {{\n" + updatedContent + "\t}\n";
	}

	// Would run gradlew run in the mind folder; it returns at once, so JaCaMo is started by hand.
	//TODO: Fix this by finding the root folder (before "env") and then going to the "mind" folder
	public static async Task RunJaCaMoApp()
	{
		return;
		var isWindows = RuntimeInformation.IsOSPlatform( OSPlatform.Windows );
		var mindPath = GetJacamoPath(Application.dataPath);
		var gradleWrapper = isWindows ? "gradlew.bat" : "./gradlew";
		var command = $"{gradleWrapper} run";
		var psi = new ProcessStartInfo {
			FileName = isWindows ? "cmd.exe" : "/bin/bash",
			Arguments = isWindows ? $"/c {command}" : $"-c \"{command}\"",
			RedirectStandardOutput = true,
			RedirectStandardError = true,
			UseShellExecute = false,
			CreateNoWindow = true,
			WorkingDirectory = mindPath
		};

		try
		{
			_jacamoProcess = Process.Start(psi);
			var output = await _jacamoProcess.StandardOutput.ReadToEndAsync();
			var error  = await _jacamoProcess.StandardError.ReadToEndAsync();
			
			_jacamoProcess.WaitForExit();

			print( "[JACAMO] Gradle output:\n" + output );
			if ( ! string.IsNullOrEmpty( error ) )
				print( "[JACAMO] Gradle error:\n" + error );
		} catch ( Exception e ) {
			print( "[JACAMO] Error during gradle start: " + e.Message );
		}
	}

	// Starts web socket connections for avatars and environment objects
	public static async Task StartWebSocketConnections(GameObject[] avatars, GameObject[] environmentArtifacts)
	{
		List<Task> tasks = new List<Task>();

		print("Connecting avatars...");
		// Start avatar web socket connections
		foreach (GameObject avatar in avatars)
		{
			AgentAvatar avatarScript = avatar.GetComponent<AgentAvatar>();

			if (avatarScript == null)
			{
				throw new Exception("The avatar" + avatar.name + " has not script Avatar");
			}

			// tasks.Add(avatarScript.connectWs());
			tasks.Add( avatarScript.startServer() );
		}

		await Task.WhenAll(tasks);

		print("Connecting envArtifacts...");
		// Start web socket connections
		foreach (GameObject envArtifact in environmentArtifacts)
		{
			Debug.Log("Starting artifact " + envArtifact.name);
			Artifact artifactScript = envArtifact.GetComponent<Artifact>();
			if (artifactScript == null)
			{
				throw new Exception("The artifact" + envArtifact.name + " has not script.");
			}

			// tasks.Add(artifactScript.connectWs());
			tasks.Add( artifactScript.startServer() );
		}

		await Task.WhenAll(tasks);
	}

	// JSON of a BrainMessage from a body to a mind. messageType chooses the type and the data: eyes (sight),
	// destinationReached (movement), supermarketDoorStatus (door), artifactStrategy (arts_info, param2 are the
	// rooms), grabbableStatus, userInteraction, and the graph and room messages of topological movement, whose
	// param is already the data.
	public static string CreateAndConvertJacamoMessageIntoJsonString(string messageType, string messagePayload, string agentEvent, string agentName, object param, object param2 = null)
	{
		// In sight: messagePayload is null. agentName is null. Param can be the name (string) or an
		// ArtifactInfo.
		// // WsMessage wsMessage = new WsMessage(messageType, messagePayload, agentEvent, agentName, param);
		// // return JsonConvert.SerializeObject(wsMessage);
		BrainMessage wsMsg;
		switch ( messageType ){
			case "eyes":
				SightData sightData;
				if ( agentEvent == "artifactSeen" ) {
					ArtifactInfo art_info = ( ArtifactInfo ) param;
					sightData = new SightData( "artifact", art_info.ArtifactType, art_info.ArtifactName );
				} else if ( agentEvent == "agentSeen" ) {
					sightData = new SightData( "agent", null, param.ToString() );
				} else {
					sightData = new SightData( "null", null, "error" );
				}
				wsMsg = new BrainMessage( "body", "vesna", "sight", sightData );
				break;

			case "destinationReached":
				MoveData moveData;
				if ( agentEvent == "reached_friend" ) {
					moveData = new MoveData( "friend", param.ToString() );
				} else if ( agentEvent == "reached_destination" ) {
					moveData = new MoveData( "place", param.ToString() );
				} else {
					moveData = new MoveData( "error", "error" );
				}
				wsMsg = new BrainMessage( "body", agentName, "movement", moveData );
				break;
			
			case "supermarketDoorStatus":
				DoorData doorData = new DoorData( (bool) param );
				wsMsg = new BrainMessage( "body", "vesna", "door", doorData );
				break;

			case "artifactStrategy":
				ArtsData artsData = null;
				artsData = param2 == null ? 
					new ArtsData( (string[]) param) :
					new ArtsData( (string[]) param, (string[]) param2);
				
				wsMsg = new BrainMessage( "body", agentName, "arts_info", artsData );
				break;
			
			case "grabbableStatus":
				wsMsg = new BrainMessage( "body", agentName, "grabbable_status", (bool) param );
				break;

			case "userInteraction":
				InteractionData interactionData = new InteractionData( (string) param );
				wsMsg = new BrainMessage( "body", agentName, "user_interaction", interactionData );
				break;
			
			case "node":
			case "edge":
			case "connector_link":
			case "door_dist":
			case "new_object":
			case "corridor":
			case "exploration_complete":
			case "current_room":
				wsMsg = new BrainMessage("body", agentName, messageType, param);
				break;

			default:
				wsMsg = new BrainMessage( "body", "vesna", "error", null );
				break;
		}
		return JsonConvert.SerializeObject( wsMsg );
	}
	// Folder named mind in startingPath or in one of its parents.
	private static string GetJacamoPath(string startingPath)
	{
		var dir = new DirectoryInfo(startingPath);
		while (dir != null)
		{
			var mindPath = Path.Combine(dir.FullName, "mind");
			if (Directory.Exists(mindPath))
				return mindPath;
			dir = dir.Parent;
		}
		
		throw new DirectoryNotFoundException("Could not find the mind folder");
	}

	// Java class of an artifact: <ArtifactType>Artifact found by JavaArtifactLocator, otherwise
	// GrabbableArtifact or GenericArtifact.
	private static string ResolveArtifactClass(Artifact script)
	{
		// The Java class can be in any package of the library (mind/src/jacaunity/env) or of the examples
		// (mind/src/env), e.g. jacaunity.env.artifacts, jacaunity.env.topologicalmovement.artifacts, examples.arcade
		string artifactType = script.ArtifactType.ToString();
		string fullClassName = JavaArtifactLocator.FindFullClassName($"{artifactType}Artifact");

		if (fullClassName != null)
			return fullClassName;
		
		if (script.isGrabbable)
			return JavaArtifactLocator.GrabbableArtifactClass;
		
		return JavaArtifactLocator.GenericArtifactClass;
	}
}
