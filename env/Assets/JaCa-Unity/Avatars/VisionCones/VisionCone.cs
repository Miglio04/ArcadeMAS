using System;
using System.Collections;
using System.Collections.Generic;
using JaCa_Unity.Avatars.VisionCones;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.AI;

[ExecuteInEditMode]
/// <summary>
/// Vision sensor of an avatar, drawn as a wedge in the editor. Several times a second it looks for objects of
/// the given layers within distance, angle and height and not occluded; shops are collected in foundArtifacts
/// and stop the agent. It also raises OnRoomNodeVisible for the room nodes in sight, used by LocalizationTest
/// and by the exploration.
/// </summary>
public class VisionCone : MonoBehaviour
{
    // Avatar game object
    private GameObject avatar;
    private NavMeshAgent agent;
    public float distance = 10;
    public float angle = 30;
    public float height = 1.0f;
    public Color meshColor = Color.red;
    [Tooltip("Layers that the sensor is interested in")]
    public LayerMask layers;
    [Tooltip("Layers that occlude the object")]
    public LayerMask occlusionLayers;
    [Tooltip("Layers of the room nodes, and event raised for each room node in sight")]
    [SerializeField, DrawIfParentHas(typeof(TopologicalMovement))] LayerMask roomNodeLayers;
    public event Action<string, Vector3> OnRoomNodeVisible;
    // True once a shop has been seen (the agent is then stopped).
    bool reachedArtifact = false;
    public bool ReachedArtifact
    {
        get { return reachedArtifact; } 
        set { reachedArtifact = value; }
    }
    // List of game objects that are inside the sensor's bound
    public List<GameObject> foundArtifacts = new List<GameObject>();
    public List<GameObject> FoundArtifacts
    {
        get { return foundArtifacts; }
    }
    // Buffer to store the colliders information that the sensor scans
    Collider[] colliders = new Collider[50];   
    int count;
    Collider[] roomBuffer = new Collider[40];
    int count2;
    HashSet<string> loggedRooms = new HashSet<string>();
    // Scans per second, instead of one scan per frame
    public int scanFrequency = 30;
    float scanInterval;
    float scanTimer;

    // Wedge drawn in the editor.
    Mesh mesh;

    protected GameObject root;
    protected AgentAvatarWithEyesAndVoice mainAvatarScript;
    
    private HashSet<GameObject> _seenThisScan = new HashSet<GameObject>();
    private HashSet<GameObject> _seenLastScan = new HashSet<GameObject>();
    private readonly List<GameObject> _toRemove = new List<GameObject>();
    
    private HashSet<GameObject> _roomsSeenThisScan = new HashSet<GameObject>();
    private HashSet<GameObject> _roomsSeenLastScan = new HashSet<GameObject>();
    private readonly List<GameObject> _roomsToRemove = new List<GameObject>();

    // Avatar the sensor belongs to (its parent).
    void Start()
    {
        root = transform.parent.gameObject;
        mainAvatarScript = root.GetComponent<AgentAvatarWithEyesAndVoice>();
        avatar = transform.parent.gameObject;
        agent = avatar.GetComponent<NavMeshAgent>();
        scanInterval = 1.0f / scanFrequency;
    }

    // Scans every scanInterval seconds.
    void Update()
    {
        scanTimer -= Time.deltaTime;
        if (scanTimer < 0)
        {
            scanTimer += scanInterval;
            Scan(); 
        }

    }

    // Objects of the layers in sight go to CheckLayer; each room node in sight raises OnRoomNodeVisible
    // (logged the first time).
    protected void Scan()
    {
        _seenThisScan.Clear();
        
        // Physics.OverlapSphereNonAlloc Computes and stores colliders touching or inside the sphere into the provided buffer
        // Use the center of the sphere, the main point of the cone
        // Specify also the layers the cone can collide
        count = Physics.OverlapSphereNonAlloc(transform.position, distance, colliders, 
            layers, QueryTriggerInteraction.Collide);
        
        for (int i = 0; i < count; i++)
        {
            GameObject obj= colliders[i].gameObject;
            if (obj.transform.IsChildOf(root.transform)) continue;
            
            if (!IsInSight(obj)) continue;
            
            _seenThisScan.Add(obj);
            
            if (!_seenLastScan.Contains(obj) && Application.isPlaying)
            {                
                CheckLayer(obj);                
            }
        }

        (_seenLastScan, _seenThisScan) = (_seenThisScan, _seenLastScan); // swaps the references
        
        count2 = Physics.OverlapSphereNonAlloc(
        transform.position, distance, roomBuffer, roomNodeLayers, 
        QueryTriggerInteraction.Collide);

        for (int i = 0; i < count2; i++)
        {
            if (IsInSight(roomBuffer[i].gameObject))
            {
                string roomName = roomBuffer[i].gameObject.name;
                if (!loggedRooms.Contains(roomName))
                {
                    loggedRooms.Add(roomName);
                    Debug.Log($"[RoomNode] Seen: {roomName}");
                }
                OnRoomNodeVisible?.Invoke(roomName, roomBuffer[i].transform.position);
            }
        }
    }

    // A shop stops the agent and is added to foundArtifacts. The "pippo" layer is a leftover test that
    // colours the object blue.
    private void CheckLayer(GameObject obj)
    {
        if (obj.CompareTag("Artifact"))
        {
            Debug.Log("Agent " + root.name + " has seen the artifact " + obj.name);
            mainAvatarScript.SetBaloonText("Artifact seen: " + obj.name.FirstCharacterToLower());
            // Prepare artifact info to send
            ArtifactInfo artifactInfo = new ArtifactInfo
            {
                ArtifactName = obj.name,
                ArtifactType = obj.GetComponent<Artifact>().ArtifactType.ToLower(),                
            };

            mainAvatarScript.SendMessageToJaCaMoBrain(
                UnityJacamoIntegrationUtil.CreateAndConvertJacamoMessageIntoJsonString("eyes", null,
                "artifactSeen", null, artifactInfo));
        }
        else if (obj.layer == LayerMask.NameToLayer("Agent"))
        {
            Debug.Log("Agent " + root.name + " has met another avatar: " + obj.transform.parent.name);
            mainAvatarScript.SetBaloonText("Agent seen: " + obj.transform.parent.name);
            mainAvatarScript.SendMessageToJaCaMoBrain(
                UnityJacamoIntegrationUtil.CreateAndConvertJacamoMessageIntoJsonString("eyes", null,
                "agentSeen", null, obj.transform.parent.name));
        }   
    }

    // Check if the object is inside the angle radius of the vision cone
    public bool IsInSight(GameObject obj)
    {
        Vector3 origin = transform.position;
        Vector3 dest = obj.transform.position;
        Vector3 direction = dest - origin;
        if(direction.y < 0 || direction.y > height)
        {
            return false;
        }

        // check if is inside angle radius of the vision cone
        direction.y = 0;
        float deltaAngle = Vector3.Angle(direction, transform.forward);
        if(deltaAngle > angle)
        {
            return false;  
        }

        origin.y += height / 2;
        dest.y = origin.y;
        if(Physics.Linecast(origin, dest, occlusionLayers))
        {
            return false; 
        }

        return true;
    }

    // Rebuilds the wedge and the scan interval when a value changes in the Inspector.
    private void OnValidate()
    {
        mesh = CreateWedgeMesh();
        scanInterval = 1.0f / scanFrequency;
    }

    // Draws the wedge, the scan sphere, the objects in range (red) and the shops found (green).
    private void OnDrawGizmos()
    {
        if (mesh)
        {
            Gizmos.color = meshColor;
            Gizmos.DrawMesh(mesh, transform.position, transform.rotation);
        }

        // Draws a wireframe sphere with center and radius
        Gizmos.DrawWireSphere(transform.position, distance);

        // For each object that collides with the cone, draw a little sphere on it
        Gizmos.color = Color.red;
        for (int i = 0; i < count; i++)
        {            
            Gizmos.DrawSphere(colliders[i].transform.position, 0.2f);
        }

        Gizmos.color = Color.green;
        foreach (var obj in foundArtifacts)
        {
            Gizmos.DrawSphere(obj.transform.position, 0.2f);
        }
    }

    /* Creating a triangle mesh each triangle has 3 vertices
     * Num triangles = 8 -> Num vertices = 8 * 3    
     */
    Mesh CreateWedgeMesh()
    {
        Mesh mesh = new Mesh();

        /* Split the mesh in segments
         * Each segment is like a piece of slice. Each segment has 4 triangles:
         * 2 triangles for the far side and 1 for bottom and top
         */
        int segments = 10;
        // 2 + 2 for left right side
        int numTriangles = (segments * 4) + 2 + 2;
        int numVertices = numTriangles * 3;

        // Define array of vertices to specify their position
        Vector3[] vertices = new Vector3[numVertices];

        int[] triangles = new int[numVertices];

        // Define main vertices for the bottom part
        Vector3 bottomCenter = Vector3.zero;
        Vector3 bottomLeft = Quaternion.Euler(0, -angle, 0) * Vector3.forward * distance;
        Vector3 bottomRight = Quaternion.Euler(0, angle, 0) * Vector3.forward * distance;

        // Define main vertices for the top part
        Vector3 topCenter = bottomCenter + Vector3.up * height;
        Vector3 topLeft = bottomLeft + Vector3.up * height;
        Vector3 topRight = bottomRight + Vector3.up * height;

        // Keep track where we are in the vertices array so define integer
        int vert = 0;

        // Draw Left side has two triangles
        vertices[vert++] = bottomCenter;
        vertices[vert++] = bottomLeft;
        vertices[vert++] = topLeft;

        vertices[vert++] = topLeft;
        vertices[vert++] = topCenter;
        vertices[vert++] = bottomCenter;

        // Draw Right side has two triangles
        vertices[vert++] = bottomCenter;
        vertices[vert++] = topCenter;
        vertices[vert++] = topRight;

        vertices[vert++] = topRight;
        vertices[vert++] = bottomRight;
        vertices[vert++] = bottomCenter;

        float currentAngle = -angle;
        float deltaAngle = (angle * 2) / segments;

        for (int i = 0; i < segments; i++)
        {            
            bottomLeft = Quaternion.Euler(0, currentAngle, 0) * Vector3.forward * distance;
            bottomRight = Quaternion.Euler(0, currentAngle + deltaAngle, 0) * Vector3.forward * distance;
         
            topLeft = bottomLeft + Vector3.up * height; 
            topRight = bottomRight + Vector3.up * height;
 
            // Draw Far side two triangles
            vertices[vert++] = bottomLeft;
            vertices[vert++] = bottomRight;
            vertices[vert++] = topRight;

            vertices[vert++] = topRight;
            vertices[vert++] = topLeft;
            vertices[vert++] = bottomLeft;

            // Top has one triangle
            vertices[vert++] = topCenter;
            vertices[vert++] = topLeft;
            vertices[vert++] = topRight;

            // Bottom has one triangle        
            vertices[vert++] = bottomCenter;
            vertices[vert++] = bottomLeft;
            vertices[vert++] = bottomRight;


            currentAngle += deltaAngle;
        }

        // one index per vertex, in order
        for (int i = 0; i < numVertices; i++)
        {
            triangles[i] = i;
        }

        mesh.vertices = vertices;
        mesh.triangles = triangles;
        mesh.RecalculateNormals();

        return mesh;
    }
}