package jacaunity.pathfinding;

import java.util.*;

/**
 * A* shortest path on the topological graph of the building, built by the Unity exploration.
 * Nodes are rooms and corridor poles (Room, CorridorPoleA/B); edges are doors (DoorFW/BW), open
 * passages (Segment) and corridor segments (Central), weighted with the NavMesh distances computed by
 * Unity (distFromA, distFromB). The heuristic is the 3D Euclidean distance to the goal, which is
 * admissible because it is never longer than the NavMesh distance.
 * Used by EnvManagerArtifact (computePath) and by the vesna internal action ComputePath.
 */
public class AStarPathfinder {


    /** Node of the topological graph. */
    public static class NodeData {
        public final String id;
        public final String type;       // Room, CorridorPoleA, CorridorPoleB
        public final int    floor;
        public final double x, y, z;

        public NodeData(String id, String type, int floor,
                        double x, double y, double z) {
            this.id    = id;
            this.type  = type;
            this.floor = floor;
            this.x     = x;
            this.y     = y;
            this.z     = z;
        }
    }

    /** Weighted edge of the graph. */
    public static class EdgeData {
        public final String from;
        public final String to;
        public final double weight;     // NavMesh distance in metres
        public final String edgeType;   // DoorFW, DoorBW, Segment, Central

        public EdgeData(String from, String to,
                        double weight, String edgeType) {
            this.from     = from;
            this.to       = to;
            this.weight   = weight;
            this.edgeType = edgeType;
        }
    }

    /** Node of the A* search, with f = g + h. */
    private static class AStarNode implements Comparable<AStarNode> {
        final String id;
        double g;   // cost from the start node
        double h;   // heuristic estimate to the goal
        double f;   // f = g + h
        AStarNode parent;

        AStarNode(String id, double g, double h, AStarNode parent) {
            this.id     = id;
            this.g      = g;
            this.h      = h;
            this.f      = g + h;
            this.parent = parent;
        }

        @Override
        public int compareTo(AStarNode other) {
            return Double.compare(this.f, other.f);
        }
    }

    // Graph

    /** nodeId → node data (position, type, floor). */
    private final Map<String, NodeData> nodes = new HashMap<>();

    /** Adjacency list: nodeId → outgoing edges. */
    private final Map<String, List<EdgeData>> adjacency = new HashMap<>();

    // Building the graph

    /**
     * Adds a node, for every node(...) received from Unity.
     */
    public void addNode(String id, String type, int floor,
                        double x, double y, double z) {
        nodes.put(id, new NodeData(id, type, floor, x, y, z));
        adjacency.putIfAbsent(id, new ArrayList<>());
    }

    /**
     * Adds an edge in both directions, for every edge(...) received from Unity. A weight of 0 or less
     * is replaced by the Euclidean distance between the two nodes.
     *
     * @param from      source node
     * @param to        target node
     * @param weight    NavMesh distance (distFromA or distFromB)
     * @param edgeType  DoorFW, DoorBW, Segment or Central
     */
    public void addEdge(String from, String to, double weight, String edgeType) {
    // Euclidean distance when the weight is 0 or negative
    if (weight <= 0 && nodes.containsKey(from) && nodes.containsKey(to)) {
        NodeData a = nodes.get(from);
        NodeData b = nodes.get(to);
        double dx = a.x - b.x;
        double dy = a.y - b.y;
        double dz = a.z - b.z;
        weight = Math.sqrt(dx*dx + dy*dy + dz*dz);
    }
    if (weight <= 0) return;

    // Edge from → to
    adjacency.putIfAbsent(from, new ArrayList<>());
    adjacency.get(from).add(new EdgeData(from, to, weight, edgeType));
    // Edge to → from
    adjacency.putIfAbsent(to, new ArrayList<>());
    adjacency.get(to).add(new EdgeData(to, from, weight, edgeType));
}

    // A* search

    // A corridor is not a node: its poles <id>_A and <id>_B are.
    private boolean isCorridor(String nodeId){
        return nodes.containsKey(nodeId + "_A") && nodes.containsKey(nodeId + "_B");
    }

    /**
     * Shortest path from startId to goalId.
     *
     * @param startId   id of the start node
     * @param goalId    id of the goal node
     * @return the node ids of the path, in order, or an empty list if there is no path
     */
    public List<String> computePath(String startId, String goalId) {
        if(isCorridor(startId) && !startId.substring(startId.length()-2).equals("_A"))
            return computePath(startId + "_A", goalId);

        if(isCorridor(goalId) && !startId.substring(goalId.length()-2).equals("_A"))
            return computePath(startId, goalId + "_A");

        if (!nodes.containsKey(startId) || !nodes.containsKey(goalId)) {
            System.out.println("[A*] Nodo non trovato: " + startId + " → " + goalId);
            return Collections.emptyList();
        }

        if (startId.equals(goalId)) {
            return Collections.singletonList(startId);
        }

        NodeData goalNode = nodes.get(goalId);

        // Open set, ordered by f = g + h
        PriorityQueue<AStarNode> openSet = new PriorityQueue<>();

        // nodeId → best g found so far
        Map<String, Double> bestG = new HashMap<>();

        // Closed set: nodes already expanded
        Set<String> closedSet = new HashSet<>();

        // Start node
        double hStart = heuristic(nodes.get(startId), goalNode);
        openSet.add(new AStarNode(startId, 0.0, hStart, null));
        bestG.put(startId, 0.0);

        while (!openSet.isEmpty()) {
            AStarNode current = openSet.poll();

            // Goal reached: rebuild the path
            if (current.id.equals(goalId)) {
                return reconstructPath(current);
            }

            // Already expanded with a lower cost: skip
            if (closedSet.contains(current.id)) continue;
            closedSet.add(current.id);

            // Expand the neighbours
            List<EdgeData> edges = adjacency.getOrDefault(current.id, Collections.emptyList());
            for (EdgeData edge : edges) {
                if (closedSet.contains(edge.to)) continue;
                if (!nodes.containsKey(edge.to))  continue;

                double tentativeG = current.g + edge.weight;

                // Update only if this path is better
                if (tentativeG < bestG.getOrDefault(edge.to, Double.MAX_VALUE)) {
                    bestG.put(edge.to, tentativeG);
                    double h = heuristic(nodes.get(edge.to), goalNode);
                    openSet.add(new AStarNode(edge.to, tentativeG, h, current));
                }
            }
        }

        // No path
        System.out.println("[A*] Nessun percorso trovato da " + startId + " a " + goalId);
        return Collections.emptyList();
    }

    // Heuristic

    /**
     * 3D Euclidean distance between the node and the goal: an admissible estimate of the remaining
     * cost, because it is never longer than the NavMesh distance.
     */
    private double heuristic(NodeData from, NodeData to) {
        double dx = from.x - to.x;
        double dy = from.y - to.y;
        double dz = from.z - to.z;
        return Math.sqrt(dx * dx + dy * dy + dz * dz);
    }

    // Path

    /**
     * Follows the parents from the goal back to the start and returns the path from start to goal.
     */
    private List<String> reconstructPath(AStarNode goal) {
        List<String> path = new ArrayList<>();
        AStarNode current = goal;
        while (current != null) {
            path.add(0, current.id); // insert at the head
            current = current.parent;
        }
        return path;
    }

    // Utilities

    /**
     * Ids of all the nodes of the graph.
     */
    public Set<String> getNodeIds() {
        return Collections.unmodifiableSet(nodes.keySet());
    }

    /**
     * Data of the node with the given id.
     */
    public NodeData getNode(String id) {
        return nodes.get(id);
    }

    /**
     * Total length of a path.
     */
    public double pathCost(List<String> path) {
        double total = 0.0;
        for (int i = 0; i < path.size() - 1; i++) {
            String from = path.get(i);
            String to   = path.get(i + 1);
            List<EdgeData> edges = adjacency.getOrDefault(from, Collections.emptyList());
            for (EdgeData e : edges) {
                if (e.to.equals(to)) {
                    total += e.weight;
                    break;
                }
            }
        }
        return total;
    }

    /**
     * Prints the path, one node per line.
     */
    public void printPath(List<String> path) {
        if (path.isEmpty()) {
            System.out.println("[A*] Nessun percorso.");
            return;
        }
        System.out.println("[A*] Percorso (" + path.size() + " nodi, " +
                           String.format("%.2f", pathCost(path)) + "m):");
        for (int i = 0; i < path.size(); i++) {
            System.out.println("  " + (i + 1) + ". " + path.get(i));
        }
    }

    // Outgoing edges of a node.
    public List<EdgeData> getAdjacency(String nodeId) {
    return adjacency.getOrDefault(nodeId, Collections.emptyList());
}

    /**
     * Writes the data of the node (type, floor, x, y, z) into out.
     */
    public void fillNodeJson(String id, org.json.JSONObject out) {
        NodeData n = nodes.get(id);
        if (n == null) return;
        out.put("type", n.type);
        out.put("floor", n.floor);
        out.put("x", n.x);
        out.put("y", n.y);
        out.put("z", n.z);
    }

    /**
     * All the edges of the graph as {from, to, weight, edgeType}. addEdge always adds both directions,
     * so every edge appears twice; loading them again with addEdge duplicates them, but the paths
     * stay the same.
     */
    public List<Object[]> getAllEdges() {
        List<Object[]> result = new ArrayList<>();
        for (List<EdgeData> edges : adjacency.values()) {
            for (EdgeData e : edges) {
                result.add(new Object[]{ e.from, e.to, e.weight, e.edgeType });
            }
        }
        return result;
    }
}