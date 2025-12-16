using System;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;

namespace Formation
{
    [Serializable]
    public struct FormationSettings
    {
        /// <summary>
        /// Formation center position
        /// </summary>
        public Vector3 position;

        /// <summary>
        /// Formation rotation
        /// </summary>
        public Quaternion rotation;

        /// <summary>
        /// Formation columns
        /// </summary>
        public int columns;

        /// <summary>
        /// Distance between units
        /// </summary>
        public Vector3 distance;

        /// <summary>
        /// Align left = 0, center = 0.5, right = 1
        /// </summary>
        public float align;

        public static Vector3 LeftCorner(FormationSettings formationSettings, Vector3 size)
        {
            float width = formationSettings.columns * (formationSettings.distance.x + size.x) - formationSettings.distance.x;
            return new Vector3(-width + size.x, 0, 0);
        }

        /// <summary>
        /// Instantly get positions of a given formation
        /// </summary>
        /// <param name="formationSettings">Formation to get positions</param>
        /// <param name="capacity">Position count</param>
        /// <param name="size">Agent size</param>
        /// <returns>Array of positions</returns>
        public static Vector3[] GetPositions(FormationSettings formationSettings, int capacity, Vector3 size, Vector2 offset)
        {
            var nColumns = new NativeArray<int>(capacity, Allocator.TempJob);
            var nRows = new NativeArray<int>(capacity, Allocator.TempJob);
            var nPositions = new NativeArray<float3>(capacity, Allocator.TempJob);

            var job = new GetFormationPositionsJob()
            {
                position = formationSettings.position,
                rotation = formationSettings.rotation,
                columns = formationSettings.columns,
                capacity = capacity,
                unitSize = new float2(size.x, size.z),
                unitDistance = new float2(formationSettings.distance.x, formationSettings.distance.z),
                align = formationSettings.align,
                offset = offset,
                resultColumns = nColumns,
                resultRows = nRows,
                resultPositions = nPositions
            };
            var handle = job.Schedule();

            handle.Complete();

            var columns = new int[nPositions.Length];
            var rows = new int[nPositions.Length];
            var positions = new Vector3[nPositions.Length];

            for (int i = 0; i < nPositions.Length; i++)
            {
                columns[i] = nColumns[i];
                rows[i] = nRows[i];
                positions[i] = new Vector3(nPositions[i].x, nPositions[i].y, nPositions[i].z);
            }

            nColumns.Dispose();
            nRows.Dispose();
            nPositions.Dispose();

            return positions;
        }
    }
    
    [BurstCompile]
    public struct GetFormationPositionsJob : IJob
    {
        /// <summary>
        /// Formation position
        /// </summary>
        [ReadOnly] 
        public float3 position;
        
        /// <summary>
        /// Formation rotation
        /// </summary>
        [ReadOnly] 
        public quaternion rotation;
        
        /// <summary>
        /// Column count
        /// </summary>
        [ReadOnly] 
        public int columns;
        
        /// <summary>
        /// Maximum units. Row count will depend on this.
        /// </summary>
        [ReadOnly] 
        public int capacity;
        
        /// <summary>
        /// 2D size of unit from the top
        /// </summary>
        [ReadOnly] 
        public float2 unitSize;
        
        /// <summary>
        /// 2D size of distance between units
        /// </summary>
        [ReadOnly] 
        public float2 unitDistance;

        /// <summary>
        /// Align last row based on align value. A value of 0 => left; 0.5 => center; 1 => right.
        /// </summary>
        [ReadOnly]
        public float align;

        /// <summary>
        /// Relative offset of positions. 
        /// ex: (.5,.5) default of middle, (.5,0) front mid, (0,0) front left, etc.
        /// </summary>
        [ReadOnly]
        public float2 offset;
        
        /// <summary>
        /// Unit columns in the formation
        /// </summary>
        [WriteOnly] 
        public NativeArray<int> resultColumns;
        
        /// <summary>
        /// Unit rows in the formation
        /// </summary>
        [WriteOnly] 
        public NativeArray<int> resultRows;
        
        /// <summary>
        /// Unit positions in the formation
        /// </summary>
        [WriteOnly] 
        public NativeArray<float3> resultPositions;

        public void Execute()
        {
            float3 right = new (1f, 0f, 0f);
            
            int rows =  capacity / columns + 1;
            float width = columns * (unitDistance.x + unitSize.x) - unitDistance.x;
            float depth = (rows - 1) * (unitDistance.y + unitSize.y) - unitDistance.y;
            // Gap is calculated from unit distance and twice of half each unit size.
            float2 gap = unitDistance + unitSize;
            // A formation with pivot at the center would have a margin half to the left and half to the front.
            float2 pivotMargin = new(-width + unitSize.x, depth - unitSize.y);
            pivotMargin *= offset;
            
            int lastRow = rows - 1;
            int lastRowColumns = capacity % columns;
            bool lastRowIsEven = lastRowColumns % 2 != 0;
            
            // Create positions
            int i = 0;
            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < columns; c++)
                {
                    if (i >= capacity)
                        break;
                    
                    int col = c;
                    int row = r;
                    float3 pos = position + math.rotate(rotation, 
                        new float3(c * gap.x + pivotMargin.x, 0, -r * gap.y + pivotMargin.y));

                    // Last row handling
                    if (lastRowColumns != 0 && r == lastRow)
                    {
                        col += (int)math.floor((columns - lastRowColumns) * align);
                        pos += math.rotate(rotation, (columns - lastRowColumns) * align * gap.x * right);
                        if (lastRowIsEven)
                        {
                            pos += math.rotate(rotation, .5f * gap.x * right);
                        }
                    }

                    resultColumns[i] = col;
                    resultRows[i] = row;
                    resultPositions[i] = pos;
                    
                    i++;
                }
            }
        }
    }
}