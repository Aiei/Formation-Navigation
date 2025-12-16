//using UnityEditor;
using UnityEngine;
using UnityEngine.Events;

namespace Formation
{
    public class AgentGroup : MonoBehaviour
    {
        [Header("Group Settings")]
        
        public Agent agentPrefab;

        public int capacity = 64;

        /// <summary>
        /// Agents of this group
        /// </summary>
        [HideInInspector] public Agent[] agents;

        /// <summary>
        /// Cache for each agent's current world positions.
        /// </summary>
        [HideInInspector] public Vector3[] agentPositions;

        /// <summary>
        /// Cache for all agents average position.
        /// </summary>
        [HideInInspector] public Vector3 avgPosition;

        /// <summary>
        /// Event that triggers when agents has spawned.
        /// </summary>
        [HideInInspector] public UnityEvent agentsSpawned = new();

        void Start()
        {
            SpawnAgents();
            agentsSpawned.Invoke();
        }

        void FixedUpdate()
        {
            avgPosition = GetAveragePosition();
            UpdateUnitPositions();
        }

        /// <summary>
        /// Spawn agents based on agent prefab, current formation, and other settings.
        /// </summary>
        private void SpawnAgents()
        {
            agents = new Agent[capacity];
            for (int i = 0; i < capacity; i++)
            {
                agents[i] = Instantiate(agentPrefab, transform.position, transform.rotation);
                agents[i].name = gameObject.name + ": Agent " + i;
            }
        }
        
        /// <summary>
        /// Update unit positions cache.
        /// </summary>
        private void UpdateUnitPositions()
        {
            if (agentPositions == null || agentPositions.Length != agents.Length)
            {
                agentPositions = new Vector3[agents.Length];
            }

            for (int i = 0; i < agents.Length; i++)
            {
                agentPositions[i] = agents[i].transform.position;
            }
        }

        /// <summary>
        /// Calculate all units average positions.
        /// </summary>
        private Vector3 GetAveragePosition()
        {
            if (agentPositions == null || agentPositions.Length == 0) return Vector3.zero;

            Vector3 totalPosition = Vector3.zero;
            for (int i = 0; i < agentPositions.Length; i++)
            {
                totalPosition += agentPositions[i];
            }
            return totalPosition / agentPositions.Length;
        }

        // void OnDrawGizmos()
        // {
        //     for (int i = 0; i < agents.Length; i++)
        //     {
        //         Handles.Label(agents[i].transform.position, i.ToString());
        //     }
           
        // }
    }
}