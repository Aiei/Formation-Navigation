using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.AI;

namespace Formation
{
    public class RigidGroupMovement : GroupMovement
    {
        public RigidGroupMovementSettings settings;

        private NavMeshAgent anchor;

        private float lastScheduled;

        private readonly Vector2 center = new(.5f, .5f);
        private readonly Vector2 front = new(.5f, 0);

        private int state = 0;

        private Vector3[] movementPositions;

        private bool isRotating = false;

        private float originalSpeed;

        // Get Formation Positions Job
        private NativeArray<int> _columns;
        private NativeArray<int> _rows;
        private NativeArray<float3> _positions;
        private JobHandle _getPositionsHandle;

        // Fluid Movement Job
        private NativeArray<int> _unitIndexes;
        private NativeArray<float3> _unitPositions;
        private NativeArray<int> _targetIndexes;
        private NativeArray<float3> _targetPositions;
        private JobHandle _fluidMovementsHandle;

        public override void BeginMovement()
        {
            // Get disabled anchor component
            anchor = gameObject.GetComponentInChildren<NavMeshAgent>(true);
            anchor.updateRotation = false;
            anchor.speed = group.agentPrefab.runSpeed;
            anchor.enabled = true;

            if (Vector3.Distance(targetFormation.position, group.avgPosition) < settings.startAnchorOffset)
            {
                ScheduleGetPositions(targetFormation.position, targetFormation.rotation, center);
                state = 5;
                return;
            }

            // Move the anchor to front
            var path = new NavMeshPath();
            
            Vector3 anchorDestination = targetFormation.position;
            anchorDestination.y = 11f;

            Vector3 anchorPosition = group.avgPosition;
            anchorPosition.y = 11f;
            
            if (anchor.CalculatePath(anchorDestination, path))
            {
                Vector3 corner = path.corners.Length > 2 ? path.corners[1] : anchorDestination;
                var cornerDirection = Vector3.Normalize(corner - anchorPosition);
                var cornerRotation = Quaternion.LookRotation(cornerDirection);
                anchor.transform.SetPositionAndRotation(anchorPosition + cornerDirection * settings.startAnchorOffset, cornerRotation);
            }

            // Command anchor to move to target
            anchor.SetDestination(anchorDestination);

            // Create positions around anchor
            Vector3 anchoredPosition = anchor.transform.position;
            anchoredPosition.y = 0f;
            ScheduleGetPositions(anchoredPosition, anchor.transform.rotation, front);

            state = 1;
        }

        public override void EndMovement()
        {
            if (_columns.IsCreated)
            {
                _getPositionsHandle.Complete();
                _columns.Dispose();
                _rows.Dispose();
                _positions.Dispose();
            }

            if (_unitIndexes.IsCreated)
            {
                _fluidMovementsHandle.Complete();
                _unitIndexes.Dispose();
                _unitPositions.Dispose();
                _targetIndexes.Dispose();
                _targetPositions.Dispose();
            }
            
            anchor.enabled = false;
        }

        void Update()
        {
            if (!anchor.enabled) return;

            if (state == 1 && _getPositionsHandle.IsCompleted)
            {
                movementPositions = CompleteGetPositions();
                
                Vector3 anchoredPosition = anchor.transform.position;
                anchoredPosition.y = 0f;
                ScheduleFluidPositions(movementPositions, anchoredPosition);
                state = 2;
            }
            else if (state == 2 && _fluidMovementsHandle.IsCompleted)
            {
                CompleteFluidPositions(movementPositions);
                lastScheduled = Time.time;
                state = 3;
            }
            else if (state == 3 && Time.time > lastScheduled + settings.interval)
            {
                if (anchor.remainingDistance < settings.stopDistance)
                {
                    ScheduleGetPositions(targetFormation.position, targetFormation.rotation, center);
                    state = 5;
                }
                else
                {
                    Vector3 anchoredPosition = anchor.transform.position;
                    anchoredPosition.y = 0f;
                    ScheduleGetPositions(anchoredPosition, anchor.transform.rotation, front);
                    state = 4;
                }
            }
            else if (state == 4 && _getPositionsHandle.IsCompleted)
            {
                movementPositions = CompleteGetPositions();
                for (int i = 0; i < movementPositions.Length; i++)
                {
                    // Adjust agents speed based on distance to formation
                    var distance = Vector3.Distance(group.agents[i].destination, group.agents[i].transform.position);
                    distance = Mathf.Clamp(distance, 0f, settings.sprintDistance);
                    var speed = Mathf.Lerp(group.agents[i].walkSpeed, group.agents[i].sprintSpeed, distance / settings.sprintDistance);
                    group.agents[i].navMeshAgent.speed = speed;

                    group.agents[i].MoveTo(movementPositions[i], anchor.transform.rotation);
                }
                lastScheduled = Time.time;
                state = 3;
            }
            else if (state == 5 && _getPositionsHandle.IsCompleted)
            {
                movementPositions = CompleteGetPositions();
                ScheduleFluidPositions(movementPositions, targetFormation.position);
                state = 6;
            }
            else if (state == 6 && _fluidMovementsHandle.IsCompleted)
            {
                CompleteFluidPositions(movementPositions);
                state = 0;
            }
        }

        void FixedUpdate()
        {
            if (state == 3 || state == 4)
            {
                RotateAnchor(Time.fixedDeltaTime);
            }
        }

        private void RotateAnchor(float step)
        {
            float currentAngle = Vector3.Angle(anchor.transform.forward, anchor.velocity);

            // Start rotating
            if (!isRotating && currentAngle > settings.angleTreshold)
            {
                isRotating = true;
                originalSpeed = anchor.speed;
                anchor.speed = originalSpeed * settings.rotatingMoveSpeed;
            }

            // Rotating
            if (anchor.velocity.sqrMagnitude > 0)
            {
                float diff = Vector3.SignedAngle(anchor.transform.forward, anchor.velocity, Vector3.up);
                anchor.transform.Rotate(Vector3.up, Mathf.Clamp(diff, -1f, 1f) * settings.rotateSpeed * step);
            }

            // Rotating is finished
            if (isRotating && currentAngle <= settings.angleTreshold)
            {
                isRotating = false;
                anchor.speed = originalSpeed;
            }
        }

        private void ScheduleGetPositions(Vector3 position, Quaternion rotation, Vector2 offset)
        {
            var formationSettings = new FormationSettings()
            {
                position = position,
                rotation = rotation,
                columns = targetFormation.columns,
                distance = targetFormation.distance,
                align = targetFormation.align
            };

            _columns = new NativeArray<int>(group.capacity, Allocator.TempJob);
            _rows = new NativeArray<int>(group.capacity, Allocator.TempJob);
            _positions = new NativeArray<float3>(group.capacity, Allocator.TempJob);

            var job = new GetFormationPositionsJob()
            {
                position = formationSettings.position,
                rotation = formationSettings.rotation,
                columns = formationSettings.columns,
                capacity = group.capacity,
                unitSize = new float2(group.agentPrefab.size.x, group.agentPrefab.size.z),
                unitDistance = new float2(formationSettings.distance.x, formationSettings.distance.z),
                align = formationSettings.align,
                offset = offset,
                resultColumns = _columns,
                resultRows = _rows,
                resultPositions = _positions
            };
            _getPositionsHandle = job.Schedule();
        }

        private Vector3[] CompleteGetPositions()
        {
            _getPositionsHandle.Complete();

            var positions = new Vector3[_positions.Length];

            for (int i = 0; i < _positions.Length; i++)
            {
                positions[i] = new Vector3(_positions[i].x, _positions[i].y, _positions[i].z);
            }

            _columns.Dispose();
            _rows.Dispose();
            _positions.Dispose();

            return positions;
        }

        private void ScheduleFluidPositions(Vector3[] positions, Vector3 positionsCenter)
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
                _targetPositions[i] = positions[i];
            }

            var job = new FluidMoveJob()
            {
                partitionColumns = targetFormation.columns,
                avgUnitPositions = group.avgPosition,
                unitIndexes = _unitIndexes,
                unitPositions = _unitPositions,
                targetCenter = positionsCenter,
                targetIndexes = _targetIndexes,
                targetPositions = _targetPositions
            };
            _fluidMovementsHandle = job.Schedule();
        }

        private void CompleteFluidPositions(Vector3[] positions)
        {
            _fluidMovementsHandle.Complete();

            var sortedAgents = new Agent[group.agents.Length];
            var sortedPositions = new Vector3[group.agents.Length];

            for (int i = 0; i < group.agents.Length; i++)
            {
                sortedAgents[i] = group.agents[_unitIndexes[i]];
                sortedPositions[i] = positions[_targetIndexes[i]];

                group.agents[i].navMeshAgent.speed = group.agents[i].runSpeed;
                sortedAgents[i].MoveTo(sortedPositions[i], targetFormation.rotation);
            }

            group.agents = sortedAgents;

            _unitIndexes.Dispose();
            _unitPositions.Dispose();
            _targetIndexes.Dispose();
            _targetPositions.Dispose();
        }
    }
}