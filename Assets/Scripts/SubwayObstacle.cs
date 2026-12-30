using UnityEngine;

namespace SubwayRunner
{
    public enum ObstacleKind
    {
        LowBarrier,   // Jump over
        HighBarrier,  // Roll under
        Train,        // Switch lane or run on top via ramp
        Ramp          // Climb onto train roof
    }

    /// <summary>
    /// Classifies subway obstacles so PlayerController applies the right collision rule
    /// (jump clearance, roll clearance, side bump, or roof climb).
    /// </summary>
    public class SubwayObstacle : MonoBehaviour
    {
        public ObstacleKind kind = ObstacleKind.LowBarrier;
    }
}
