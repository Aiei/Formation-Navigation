using UnityEngine;

namespace Formation
{
    [CreateAssetMenu(fileName = "Rigid Group Movement Settings", menuName = "Formation/Movement/Rigid Group Movement", order = 0)]
    public class RigidGroupMovementSettings : ScriptableObject
    {
        [Tooltip("Offset of anchor starting position to path direction. Best value is how far group front line to their average positions.")]
        public float startAnchorOffset = 7.5f;

        [Tooltip("How far from formation till agents starts sprint.")]
        public float sprintDistance = 4f;

        [Tooltip("Distance for destination stoppping.")]
        public float stopDistance = 1f;

        [Header("Turning Settings")]

        [Tooltip("Rotating speed")]
        public float rotateSpeed = 15f;

        [Tooltip("Move speed multiplier when rotating.")]
        public float rotatingMoveSpeed = .5f;

        [Tooltip("Minimum angle for rotating.")]
        public float angleTreshold = 5f;

        [Header("Timing")]

        [Tooltip("Interval of calculation.")]
        public float interval = .5f;
    }
}