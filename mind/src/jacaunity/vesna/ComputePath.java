package jacaunity.vesna;

import jason.asSemantics.*;
import jason.asSyntax.*;
import jason.bb.BeliefBase;
import jacaunity.pathfinding.AStarPathfinder;

import java.util.Iterator;
import java.util.List;

/**
 * Internal action that computes the shortest path (A*) on the topological graph known by the agent.
 * It builds the graph from the agent's beliefs node, edge, connector_link and door_dist, sent by
 * Unity during the exploration, so it does not need the environment manager. Used by the explorer;
 * the other agents ask EnvManagerArtifact.computePath.
 *
 * Use: jacaunity.vesna.ComputePath(StartId, GoalId, Path, Cost)
 *   StartId [in]  id of the start node (e.g. "Office1");
 *   GoalId  [in]  id of the goal node. If it is a corridor, the nearer of its poles <id>_A, <id>_B is used;
 *   Path    [out] list of the node ids of the path ([N1, N2, ...]);
 *   Cost    [out] length of the path in metres.
 * When there is no path, Path = [] and Cost = 0: the action does not fail, so the plan must check Path.
 */
public class ComputePath extends DefaultInternalAction {

    // Exactly four arguments.
    @Override
    public int getMinArgs() { return 4; }

    @Override
    public int getMaxArgs() { return 4; }

    @Override
    public Object execute(TransitionSystem ts, Unifier un, Term[] args) throws Exception {

        // Input parameters
        String startId = ((StringTerm) args[0]).getString();
        String goalId  = ((StringTerm) args[1]).getString();

        // Graph built from the beliefs
        AStarPathfinder pathfinder = new AStarPathfinder();
        BeliefBase bb = ts.getAg().getBB();

        // Nodes
        // Belief: node(Id, Type, Floor, X, Y, Z, CorridorId, PoleLabel, WsPort)
        Iterator<Literal> nodeIt = bb.iterator();

        if (nodeIt != null) {
            while (nodeIt.hasNext()) {
                Literal bel = nodeIt.next();
                if (bel.getFunctor().equals("node") && bel.getArity() == 9) {
                    try {
                        String id    = ((StringTerm) bel.getTerm(0)).getString();
                        String type  = ((StringTerm) bel.getTerm(1)).getString();
                        int    floor = (int) ((NumberTerm) bel.getTerm(2)).solve();
                        double x     = ((NumberTerm) bel.getTerm(3)).solve();
                        double y     = ((NumberTerm) bel.getTerm(4)).solve();
                        double z     = ((NumberTerm) bel.getTerm(5)).solve();
                        pathfinder.addNode(id, type, floor, x, y, z);
                    } catch (Exception e) {
                        // malformed node: skipped
                    }
                }
            }
        }
        System.out.println("[ComputePath] Nodi caricati: " + pathfinder.getNodeIds().size());


        // Edges. The weight depends on the direction: fw = distFromA, bw = distFromB,
        // seg = the known one, none = door distance between the two rooms; central edges are skipped.
        // Belief: edge(GoName, From, To, Floor, EdgeType, DoorState,
        //              Side, Dir, DistA, DistB, WsPort, IsPhysical)
        Iterator<Literal> edgeIt = bb.iterator();
        int edgeCount = 0;
        if (edgeIt != null) {
            while (edgeIt.hasNext()) {
                Literal bel = edgeIt.next();
                if (bel.getFunctor().equals("edge") && bel.getArity() == 12) {
                    try {
                        String from     = ((StringTerm) bel.getTerm(1)).getString();
                        String to       = ((StringTerm) bel.getTerm(2)).getString();
                        String edgeType = ((StringTerm) bel.getTerm(4)).getString();
                        String dir      = ((StringTerm) bel.getTerm(7)).getString();
                        double distA    = ((NumberTerm) bel.getTerm(8)).solve();
                        double distB    = ((NumberTerm) bel.getTerm(9)).solve();

                        double weight = 0.0;
                        switch (dir) {
                            case "fw"      -> weight = distA;
                            case "bw"      -> weight = distB;
                            case "seg"     -> weight = distA > 0 ? distA : distB;
                            case "central" -> { continue; }
                            case "none"    -> weight = getDoorDist(bb, from, to);
                        }

                        pathfinder.addEdge(from, to, weight, edgeType);
                        edgeCount++;

                    } catch (Exception e) {
                        System.out.println("[ComputePath] Errore arco: " + e.getMessage());
                    }
                }
            }
        }

        // Connector nodes (stairs, lifts).
        // Belief: connector_link(Id, FloorA, FloorB, Bidir, PosAx,PosAy,PosAz, PosBx,PosBy,PosBz)
        // Connectors arrive only as connector_link: without this loop the node would be missing and A*
        // would drop the edges that reach it, leaving the floors disconnected.
        Iterator<Literal> connIt = bb.iterator();
        int connCount = 0;
        if (connIt != null) {
            while (connIt.hasNext()) {
                Literal bel = connIt.next();
                if (bel.getFunctor().equals("connector_link") && bel.getArity() == 10) {
                    try {
                        String id     = ((StringTerm) bel.getTerm(0)).getString();
                        int    floorA = (int) ((NumberTerm) bel.getTerm(1)).solve();
                        double x      = ((NumberTerm) bel.getTerm(4)).solve(); // posA: side of floorA
                        double y      = ((NumberTerm) bel.getTerm(5)).solve();
                        double z      = ((NumberTerm) bel.getTerm(6)).solve();
                        pathfinder.addNode(id, "Connector", floorA, x, y, z);
                        connCount++;
                    } catch (Exception e) {
                        // malformed connector: skipped
                    }
                }
            }
        }
        System.out.println("[ComputePath] Connettori caricati: " + connCount);
        System.out.println("[ComputePath] Archi caricati: " + edgeCount);

        // Goal: if it is not a node (e.g. the corridor "Corridor2"), try its poles _A and _B and
        // keep the cheaper path
        List<String> path;
        double cost;

        if (pathfinder.getNodeIds().contains(goalId)) {
            path = pathfinder.computePath(startId, goalId);
            cost = pathfinder.pathCost(path);
        } else {
            String poleA = goalId + "_A";
            String poleB = goalId + "_B";

            List<String> pathA = pathfinder.getNodeIds().contains(poleA)
                    ? pathfinder.computePath(startId, poleA) : List.of();
            double costA = pathA.isEmpty() ? Double.MAX_VALUE : pathfinder.pathCost(pathA);

            List<String> pathB = pathfinder.getNodeIds().contains(poleB)
                    ? pathfinder.computePath(startId, poleB) : List.of();
            double costB = pathB.isEmpty() ? Double.MAX_VALUE : pathfinder.pathCost(pathB);

            if (costA == Double.MAX_VALUE && costB == Double.MAX_VALUE) {
                path = List.of();
                cost = 0.0;
            } else if (costA <= costB) {
                path = pathA;
                cost = costA;
            } else {
                path = pathB;
                cost = costB;
            }

            System.out.println("[ComputePath] Goal '" + goalId + "' è un corridoio -> "
                    + poleA + " (" + costA + "m) vs " + poleB + " (" + costB + "m)");
        }

        pathfinder.printPath(path);

       // Jason list [N1, N2, ...]
        ListTerm pathList = new ListTermImpl();
        for (String nodeId : path) {
            pathList.add(ASSyntax.createString(nodeId));
        }

        // Output parameters
        return un.unifies(args[2], pathList) &&
            un.unifies(args[3], ASSyntax.createNumber(cost));
    }


    // Distance through the door between two rooms, from door_dist(From, To, _, Dist) in either order; 0 if unknown.
    private double getDoorDist(BeliefBase bb, String from, String to) {
       Iterator<Literal> it = bb.iterator();
        if (it == null) return 0.0;

        while (it.hasNext()) {
            Literal bel = it.next();
            if (bel.getFunctor().equals("door_dist") && bel.getArity() == 4) {
                try {
                    String roomA = ((StringTerm) bel.getTerm(0)).getString();
                    String roomB = ((StringTerm) bel.getTerm(1)).getString();

                    if ((roomA.equals(from) && roomB.equals(to)) ||
                        (roomA.equals(to)   && roomB.equals(from))) {
                        return ((NumberTerm) bel.getTerm(3)).solve();
                    }
                } catch (Exception e) {
                    // skip
                }
            }
        }
        return 0.0;
    }
}