using UnityEngine;

namespace Formation.Tests
{
    public class FormationQualityMetrics : MonoBehaviour
    {
        public AgentGroup group;
        public FormationSettings targetFormation;

        /// <summary>
        /// Calculate formation cohesion based on distance variance
        /// </summary>
        public float CalculateCohesion()
        {
            if (group.agents.Length < 2) return 1f;

            float[] distances = new float[group.agents.Length - 1];
            float sumDistance = 0f;

            for (int i = 0; i < group.agents.Length - 1; i++)
            {
                distances[i] = Vector3.Distance(
                    group.agents[i].transform.position,
                    group.agents[i + 1].transform.position
                );
                sumDistance += distances[i];
            }

            float meanDistance = sumDistance / distances.Length;
        
            // Calculate standard deviation
            float variance = 0f;
            for (int i = 0; i < distances.Length; i++)
            {
                variance += Mathf.Pow(distances[i] - meanDistance, 2);
            }
            float stdDev = Mathf.Sqrt(variance / distances.Length);

            return 1f - (stdDev / meanDistance);
        }

        /// <summary>
        /// Calculate position accuracy compared to target formation
        /// </summary>
        public float CalculatePositionAccuracy(Vector3[] targetPositions, float maxAllowedError = 1f)
        {
            float totalAccuracy = 0f;

            for (int i = 0; i < group.agents.Length; i++)
            {
                float error = Vector3.Distance(group.agents[i].transform.position, targetPositions[i]);
                float accuracy = 1f - Mathf.Clamp01(error / maxAllowedError);
                totalAccuracy += accuracy;
            }

            return totalAccuracy / group.agents.Length;
        }
    }
}