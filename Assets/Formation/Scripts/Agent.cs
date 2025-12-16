using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

namespace Formation
{
    public class Agent : MonoBehaviour
    {
        public Vector3 size;

        public NavMeshAgent navMeshAgent;

        public Animator animator;

        public float walkSpeed = 1f;

        public float runSpeed = 3f;

        public float sprintSpeed = 4f;

        [HideInInspector] public Vector3 destination;

        [HideInInspector] public Quaternion targetRotation;

        /// <summary> Last time stamp of speed change. </summary>
        private float lastAdapt;

        void Update()
        {
            RotateAtPosition(Time.deltaTime);
        }

        public void MoveTo(Vector3 newDestination, Quaternion newRotation)
        {
            destination = newDestination;
            navMeshAgent.SetDestination(destination);
            targetRotation = newRotation;
        }

        /// <summary>
        /// Rotate agent toward their position rotation when they reach destination.
        /// </summary>
        /// <param name="step">Time step</param>
        private void RotateAtPosition(float step)
        {
            if (Vector3.SqrMagnitude(destination - transform.position) < .2f)
            {
                transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRotation, 180f * step);
            }
        }
    }
}