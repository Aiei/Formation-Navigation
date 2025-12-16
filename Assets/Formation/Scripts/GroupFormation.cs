using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Events;

namespace Formation
{
    public class GroupFormation : MonoBehaviour
    {
        public AgentGroup group;

        public int defaultColumns = 8;

        public float defaultDistance = .5f;

        /// <summary>
        /// Current desired formation
        /// </summary>
        [HideInInspector] public FormationSettings formationSettings;

        /// <summary>
        /// Cache for agents formation completeness.
        /// </summary>
        [HideInInspector] public float formationCompleteness;

        /// <summary>
        /// Event that invoked whenever this group completed a movement.
        /// </summary>
        [HideInInspector] public UnityEvent completedMovement = new();

        private GroupMovement movement;

        public RigidGroupMovementSettings rigidMovementSettings;

        void Awake()
        {
            group.agentsSpawned.AddListener(InitializeFormation);
        }

        void FixedUpdate()
        {
            if (group.agents == null || group.agents.Length == 0) return;

            formationCompleteness = GetCompleteness(.5f);

            if (formationCompleteness > .6f && movement != null)
            {
                Destroy(movement);
                movement = null;
                completedMovement.Invoke();
            }

            var pos = FormationSettings.LeftCorner(formationSettings, group.agentPrefab.size);
            Debug.DrawLine(pos, pos + Vector3.up, Color.beige);
        }

        public void MoveTo(FormationSettings targetFormation, Vector3[] targetPositions)
        {
            if (movement == null)
            {
                movement = gameObject.AddComponent<RigidGroupMovement>();
            }
            else
            {
                movement.EndMovement();
            }
            formationSettings = targetFormation;
            movement.group = group;
            movement.targetFormation = targetFormation;
            movement.agentDestinations = targetPositions;
            movement.GetComponent<RigidGroupMovement>().settings = rigidMovementSettings;
            movement.BeginMovement();
        }

        /// <summary>
        /// Initialize and teleport agents position according to formation.
        /// </summary>
        void InitializeFormation()
        {
            // Set initial formation
            formationSettings = new FormationSettings()
            {
                position = transform.position,
                rotation = transform.rotation,
                columns = defaultColumns,
                distance = new Vector3(defaultDistance, 0, defaultDistance),
                align = .5f
            };
            group.agentPositions = FormationSettings.GetPositions(
                formationSettings, group.agents.Length, group.agentPrefab.size, Vector2.one * .5f);

            // Teleport each agents to their formation positions
            for (int i = 0; i < group.agents.Length; i++)
            {
                group.agents[i].transform.SetPositionAndRotation(group.agentPositions[i], formationSettings.rotation);
            }
        }

        /// <summary>
        /// Get completeness of the current unit positions compared to current formation.
        /// </summary>
        /// <param name="closeDistance">How close a position to be considered as complete.</param>
        /// <returns>Range from 0 to 1 on how complete it is.</returns>
        private float GetCompleteness(float closeDistance)
        {
            int complete = 0;
            
            // Compare unit average position and formation position.
            float formationDistance = Vector3.Distance(group.avgPosition, formationSettings.position);
            if (formationDistance < closeDistance * 2)
                complete += group.agents.Length; // This worth half of the calculation.
            
            // Compare each unit current position to their formation position.
            for (int i = 0; i < group.agents.Length; i++)
            {
                float agentDistance = Vector3.Distance(group.agents[i].destination, group.agentPositions[i]);
                if (agentDistance < closeDistance)
                    complete++;
            }

            return complete / (group.agents.Length * 2f);
        }
    }
}