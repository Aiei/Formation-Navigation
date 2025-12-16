using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;

namespace Formation
{
    public class FluidMovement : GroupMovement
    {
        private NativeArray<int> _unitIndexes;
        private NativeArray<float3> _unitPositions;
        private NativeArray<int> _targetIndexes;
        private NativeArray<float3> _targetPositions;
        private FluidMoveJob job;
        private JobHandle handle;
        private bool waitingForJob;

        private readonly float interval = 1f;
        private float lastScheduled;

        public override void BeginMovement()
        {
            waitingForJob = false;
        }

        public override void EndMovement()
        {
            //
        }

        void FixedUpdate()
        {
            if (!waitingForJob && Time.time > lastScheduled + interval)
            {
                Schedule();
                waitingForJob = true;
                lastScheduled = Time.time;
            }
        }

        void Update()
        {
            if (waitingForJob && handle.IsCompleted)
            {
                waitingForJob = false;
                Complete();
            }
        }

        private void Schedule()
        {
            _unitIndexes = new NativeArray<int>(group.agents.Length, Allocator.TempJob);
            _unitPositions = new NativeArray<float3>(group.agents.Length, Allocator.TempJob);
            _targetIndexes = new NativeArray<int>(group.agents.Length, Allocator.TempJob);
            _targetPositions = new NativeArray<float3>(group.agents.Length, Allocator.TempJob);

            for (int i = 0; i < group.agents.Length; i++)
            {
                _unitIndexes[i] = i;
                _targetIndexes[i] = i;
                _unitPositions[i] = group.agentPositions[i];
                _targetPositions[i] = agentDestinations[i];
            }

            job = new FluidMoveJob()
            {
                partitionColumns = targetFormation.columns,
                avgUnitPositions = group.avgPosition,
                unitIndexes = _unitIndexes,
                unitPositions = _unitPositions,
                targetCenter = targetFormation.position,
                targetIndexes = _targetIndexes,
                targetPositions = _targetPositions
            };
            handle = job.Schedule();
        }

        private void Complete()
        {
            handle.Complete();

            for (int i = 0; i < group.agentPositions.Length; i++)
            {
                group.agents[_unitIndexes[i]].MoveTo(agentDestinations[_targetIndexes[i]], targetFormation.rotation);
            }

            _unitIndexes.Dispose();
            _unitPositions.Dispose();
            _targetIndexes.Dispose();
            _targetPositions.Dispose();
        }

        public static Vector3[] FluidPositions(Vector3[] starts, Vector3 startCenter,
            Vector3[] destinations, Vector3 destinationCenter, int columns)
        {
            var unitIndexes = new NativeArray<int>(starts.Length, Allocator.TempJob);
            var unitPositions = new NativeArray<float3>(starts.Length, Allocator.TempJob);
            var targetIndexes = new NativeArray<int>(starts.Length, Allocator.TempJob);
            var targetPositions = new NativeArray<float3>(starts.Length, Allocator.TempJob);

            for (int i = 0; i < starts.Length; i++)
            {
                unitIndexes[i] = i;
                targetIndexes[i] = i;
                unitPositions[i] = starts[i];
                targetPositions[i] = destinations[i];
            }

            var job = new FluidMoveJob()
            {
                partitionColumns = columns,
                avgUnitPositions = startCenter,
                unitIndexes = unitIndexes,
                unitPositions = unitPositions,
                targetCenter = destinationCenter,
                targetIndexes = targetIndexes,
                targetPositions = targetPositions
            };

            var handle = job.Schedule();
            handle.Complete();

            var result = new Vector3[starts.Length];

            for (int i = 0; i < starts.Length; i++)
            {
                result[unitIndexes[i]] = destinations[targetIndexes[i]];
            }

            unitIndexes.Dispose();
            unitPositions.Dispose();
            targetIndexes.Dispose();
            targetPositions.Dispose();

            return result;
        }
    }
    
    [BurstCompile]
    public struct FluidMoveJob : IJob
    {
        /// <summary>
        /// Partition columns should be based on
        /// </summary>
        [ReadOnly]
        public int partitionColumns;
        
        /// <summary>
        /// Array of unit index that will be sorted
        /// </summary>
        public NativeArray<int> unitIndexes;
        
        /// <summary>
        /// Array of unit current positions
        /// </summary>
        public NativeArray<float3> unitPositions;
        
        /// <summary>
        /// Point of average unit positions
        /// </summary>
        [ReadOnly]
        public float3 avgUnitPositions;
        
        /// <summary>
        /// Array of position index that will be sorted
        /// </summary>
        public NativeArray<int> targetIndexes;
        
        /// <summary>
        /// Array of target positions
        /// </summary>
        public NativeArray<float3> targetPositions;
        
        /// <summary>
        /// Center of target positions
        /// </summary>
        [ReadOnly]
        public float3 targetCenter;

        public void Execute()
        {
            float3 up = new float3(0f, 1f, 0f);
            float3 direction = math.normalize(avgUnitPositions - targetCenter);
            quaternion directionRotation = quaternion.LookRotationSafe(direction, up);
            quaternion reversedRotation = math.inverse(directionRotation);
            
            // Change position values as relative to average unit positions
            for (int i = 0; i < unitPositions.Length; i++)
            {
                float3 relativePosition = unitPositions[i] - avgUnitPositions;
                unitPositions[i] = math.mul(reversedRotation, relativePosition);
                
                float3 relativeTarget = targetPositions[i] - avgUnitPositions;
                targetPositions[i] = math.mul(reversedRotation, relativeTarget);
            }
            
            // Sort all positions by z axis using quick sort
            SortByZ(ref unitPositions, ref unitIndexes);
            SortByZ(ref targetPositions, ref targetIndexes);
            
            int partitionRows = unitPositions.Length / partitionColumns + 1;
            int partitionLastRowColumns = unitPositions.Length % partitionColumns;

            int n = 0;
            // Split positions by partition rows
            for (int r = 0; r < partitionRows; r++)
            {
                int sortLength = partitionColumns;
                if (unitPositions.Length - n < partitionColumns)
                {
                    sortLength = partitionLastRowColumns;
                }
                
                // Sort each partitions by x axis using quick sort
                NativeSlice<int> unitIndexesSlice = new(unitIndexes, r * partitionColumns, sortLength);
                NativeSlice<float3> unitPositionsSlice = new(unitPositions, r * partitionColumns, sortLength);
                SortByX(ref unitPositionsSlice, ref unitIndexesSlice);
                
                NativeSlice<int> targetIndexesSlice = new(targetIndexes, r * partitionColumns, sortLength);
                NativeSlice<float3> targetPositionsSlice = new(targetPositions, r * partitionColumns, sortLength);
                SortByX(ref targetPositionsSlice, ref targetIndexesSlice);

                for (int c = 0; c < partitionColumns; c++)
                {
                    if (n >= unitPositions.Length) break;

                    n++;
                }
            }
        }
        
        /// <summary>
        /// Custom quick sort implementation to handle separated positions and indexes, sorted by z axis
        /// </summary>
        private static void SortByZ(ref NativeArray<float3> positions, ref NativeArray<int> indexes)
        {
            for (int i = 0; i < positions.Length; i++)
            {
                int currentIndex = indexes[i];
                float3 currentPosition = positions[i];
                
                int j = i - 1;
                while (j >= 0 && positions[j].z > currentPosition.z)
                {
                    indexes[j + 1] = indexes[j];
                    positions[j + 1] = positions[j];
                    j--;
                }
                
                indexes[j + 1] = currentIndex;
                positions[j + 1] = currentPosition;
            }
        }
        
        /// <summary>
        /// Custom quick sort implementation to handle separated positions and indexes, sorted by x axis
        /// </summary>
        private static void SortByX(ref NativeSlice<float3> positions, ref NativeSlice<int> indexes)
        {
            for (int i = 0; i < positions.Length; i++)
            {
                int currentIndex = indexes[i];
                float3 currentPosition = positions[i];
                
                int j = i - 1;
                while (j >= 0 && positions[j].x < currentPosition.x)
                {
                    indexes[j + 1] = indexes[j];
                    positions[j + 1] = positions[j];
                    j--;
                }
                
                indexes[j + 1] = currentIndex;
                positions[j + 1] = currentPosition;
            }
        }
    }
}
