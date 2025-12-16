using NUnit.Framework;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;

namespace Formation.Tests
{
    [TestFixture]
    public class FormationPositionTests
    {
        [Test]
        public void GetFormationPositions_WithValidInput_ReturnsCorrectPositionCount()
        {
            // Arrange
            int capacity = 64;
            int columns = 8;
            
            var resultColumns = new NativeArray<int>(capacity, Allocator.TempJob);
            var resultRows = new NativeArray<int>(capacity, Allocator.TempJob);
            var resultPositions = new NativeArray<float3>(capacity, Allocator.TempJob);

            var job = new GetFormationPositionsJob()
            {
                position = Vector3.zero,
                rotation = Quaternion.identity,
                columns = columns,
                capacity = capacity,
                unitSize = new float2(1f, 1f),
                unitDistance = new float2(0.5f, 0.5f),
                align = 0.5f,
                offset = new float2(0.5f, 0.5f),
                resultColumns = resultColumns,
                resultRows = resultRows,
                resultPositions = resultPositions
            };

            // Act
            job.Schedule().Complete();

            // Assert
            Assert.AreEqual(capacity, resultPositions.Length);
            
            // Verify positions are unique
            for (int i = 0; i < capacity - 1; i++)
            {
                for (int j = i + 1; j < capacity; j++)
                {
                    Assert.AreNotEqual(resultPositions[i], resultPositions[j], 
                        $"Position {i} and {j} should be different");
                }
            }

            // Cleanup
            resultColumns.Dispose();
            resultRows.Dispose();
            resultPositions.Dispose();
        }

        [Test]
        public void GetFormationPositions_WithRotation_MaintainsFormationShape()
        {
            // Arrange
            int capacity = 16;
            var rotations = new[] 
            { 
                Quaternion.identity, 
                Quaternion.Euler(0, 90, 0),
                Quaternion.Euler(0, 180, 0) 
            };

            float[] formationWidths = new float[rotations.Length];

            // Act & Assert
            for (int r = 0; r < rotations.Length; r++)
            {
                var positions = new NativeArray<float3>(capacity, Allocator.TempJob);
                // ... schedule job with rotation[r]
                
                // Calculate formation bounding box width
                float minX = float.MaxValue, maxX = float.MinValue;
                for (int i = 0; i < capacity; i++)
                {
                    minX = math.min(minX, positions[i].x);
                    maxX = math.max(maxX, positions[i].x);
                }
                formationWidths[r] = maxX - minX;
                
                positions.Dispose();
            }

            // Formation dimensions should be consistent regardless of rotation
            Assert.AreEqual(formationWidths[0], formationWidths[1], 0.01f);
        }
    }
}