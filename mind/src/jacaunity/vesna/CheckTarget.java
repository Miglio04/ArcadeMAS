package jacaunity.vesna;

import jason.asSemantics.*;
import jason.asSyntax.*;

import java.io.*;
import java.nio.file.*;

/**
 * Internal action that reads the target chosen in Unity (graph_snapshots/target.json, written by
 * the Unity target selector) and succeeds only when it has changed since the last call.
 * Use: jacaunity.vesna.CheckTarget(Target, Artifact), both strings; Artifact is "" when the target
 * is a room. Used by the explorer to receive navigation goals from Unity.
 */
public class CheckTarget extends DefaultInternalAction {

    private static final String TARGET_FILE = graphSnapshotsFolder().resolve("target.json").toString();

    /**
     * Folder of the graph snapshots, the same as Application.persistentDataPath/graph_snapshots in Unity
     * (company "DefaultCompany", product "JaCaMoIntegration"). The base folder depends on the
     * operating system: AppData/LocalLow on Windows, Library/Application Support on macOS,
     * .config/unity3d on Linux. Same as EnvManagerArtifact.graphSnapshotsFolder, repeated here so
     * that vesna doesn't depend on the artifacts.
     */
    private static Path graphSnapshotsFolder() {
        String home = System.getProperty("user.home");
        String os = System.getProperty("os.name").toLowerCase();
        Path appData;
        if (os.contains("win"))
            appData = Paths.get(home, "AppData", "LocalLow");
        else if (os.contains("mac"))
            appData = Paths.get(home, "Library", "Application Support");
        else
            appData = Paths.get(home, ".config", "unity3d");
        return appData.resolve("DefaultCompany").resolve("JaCaMoIntegration").resolve("graph_snapshots");
    }

    // Last target returned, so that the same target is not returned twice.
    private String lastSignature = null;

    // Fails if the file is missing, has no target or has the same target as the last call.
    @Override
    public Object execute(TransitionSystem ts, Unifier un, Term[] args) throws Exception {

        File f = new File(TARGET_FILE);
        if (!f.exists()) return false;

        String content;
        try {
            content = new String(Files.readAllBytes(f.toPath()), "UTF-8");
        } catch (IOException e) {
            return false;
        }

        String target = extractStringField(content, "target");
        if (target == null || target.isEmpty()) return false;

        String artifact = extractStringField(content, "artifact");
        if (artifact == null) artifact = "";

        String signature = target + "|" + artifact;
        if (signature.equals(lastSignature)) return false;
        lastSignature = signature;

        boolean ok = un.unifies(args[0], ASSyntax.createString(target));

        if (args.length >= 2) {
            ok = ok && un.unifies(args[1], ASSyntax.createString(artifact));
        }

        return ok;
    }

    // Value of a string field of the JSON, read without a parser; null if missing.
    private String extractStringField(String json, String key) {
        int keyIdx = json.indexOf("\"" + key + "\"");
        if (keyIdx < 0) return null;
        int colonIdx = json.indexOf(':', keyIdx);
        if (colonIdx < 0) return null;
        int firstQuote = json.indexOf('"', colonIdx + 1);
        if (firstQuote < 0) return null;
        int secondQuote = json.indexOf('"', firstQuote + 1);
        if (secondQuote < 0) return null;
        return json.substring(firstQuote + 1, secondQuote);
    }

    // Value of a numeric field of the JSON; null if missing. Not used.
    private Double extractNumberField(String json, String key) {
        int keyIdx = json.indexOf("\"" + key + "\"");
        if (keyIdx < 0) return null;
        int colonIdx = json.indexOf(':', keyIdx);
        if (colonIdx < 0) return null;
        int i = colonIdx + 1, n = json.length();
        while (i < n && Character.isWhitespace(json.charAt(i))) i++;
        int start = i;
        while (i < n && "+-0123456789.eE".indexOf(json.charAt(i)) >= 0) i++;
        if (i == start) return null;
        try {
            return Double.parseDouble(json.substring(start, i));
        } catch (NumberFormatException e) {
            return null;
        }
    }
}