// Generic agent of the library: the plans that every embodied agent needs.
// An agent includes it and adds its own plans; the movement plans (directMovement.asl or
// topologicalMovement.asl) are added by the file that Unity generates, generatedFiles/<movement><Type>.asl.

// Artifact search through the environment manager, exclusive access, grab and release
{ include("libraryPlans/artifactPlans.asl") }
// Messages to the Unity body through the agent artifact
{ include("libraryPlans/communicationPlans.asl") }
// What the avatar sees
{ include("libraryPlans/detectionPlans.asl") }
// reach_dest, used by every movement model
{ include("libraryPlans/movementPlans/basicMovementPlans.asl") }