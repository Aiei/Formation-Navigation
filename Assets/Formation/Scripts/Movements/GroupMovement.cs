using UnityEngine;

namespace Formation
{
    public abstract class GroupMovement : MonoBehaviour
    {
        [HideInInspector] public AgentGroup group;

        [HideInInspector] public FormationSettings targetFormation;

        [HideInInspector] public Vector3[] agentDestinations;

        public virtual void BeginMovement()
        {
            // Override
        }

        public abstract void EndMovement();

        void OnDestroy()
        {
            EndMovement();
        }
    }
}
