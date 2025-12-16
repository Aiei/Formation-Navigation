using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.AI;

namespace Formation
{
    public class RigidMovement : GroupMovement
    {
        private NavMeshAgent anchor;

        [Tooltip("Angular speed")]
        public float rotateSpeed = 15f;

        [Tooltip("Move speed multiplier when rotating")]
        public float rotatingMoveSpeed = 0.5f;

        public float angleTreshold = 5f;

        [HideInInspector] public bool isRotating = false;

        private float originalSpeed;

        private readonly float interval = 0.5f;

        private float lastScheduled = 0;

        private const float distanceToTargetRotate = 5f;

        public override void BeginMovement()
        {
            // Get disabled anchor component
            anchor = gameObject.GetComponentInChildren<NavMeshAgent>(true);
            anchor.updateRotation = false;
            anchor.enabled = true;


            // Move the anchor to front
            var path = new NavMeshPath();

            if (anchor.CalculatePath(targetFormation.position, path))
            {
                Vector3 corner = path.corners.Length > 2 ? path.corners[1] : targetFormation.position;
                var nextCornerDirection = Vector3.Normalize(corner - group.avgPosition);
                var nextCornerRotation = Quaternion.LookRotation(nextCornerDirection);
                anchor.transform.SetPositionAndRotation(group.avgPosition + nextCornerDirection * 9f, nextCornerRotation);
            }

            // Command anchor to move to target
            anchor.SetDestination(targetFormation.position);

            // Create positions around anchor
            var anchoredFormation = new FormationSettings()
            {
                position = anchor.transform.position,
                rotation = anchor.transform.rotation,
                columns = targetFormation.columns,
                distance = targetFormation.distance,
                align = targetFormation.align
            };
            var anchoredPositions = FormationSettings.GetPositions(anchoredFormation, group.capacity, group.agentPrefab.size,
                new Vector2(.5f, .5f));

            // Fluid move agents around anchor
            var unitIndexes = new NativeArray<int>(group.agents.Length, Allocator.TempJob);
            var unitPositions = new NativeArray<float3>(group.agents.Length, Allocator.TempJob);
            var targetIndexes = new NativeArray<int>(group.agents.Length, Allocator.TempJob);
            var targetPositions = new NativeArray<float3>(group.agents.Length, Allocator.TempJob);
            for (int i = 0; i < group.agents.Length; i++)
            {
                unitIndexes[i] = i;
                targetIndexes[i] = i;
                unitPositions[i] = group.agentPositions[i];
                targetPositions[i] = anchoredPositions[i];
            }
            var job = new FluidMoveJob()
            {
                partitionColumns = targetFormation.columns,
                avgUnitPositions = group.avgPosition,
                unitIndexes = unitIndexes,
                unitPositions = unitPositions,
                targetCenter = anchor.transform.position,
                targetIndexes = targetIndexes,
                targetPositions = targetPositions
            };
            var handle = job.Schedule();
            handle.Complete();

            var sortedAgents = new Agent[group.agents.Length];
            var sortedPositions = new Vector3[group.agents.Length];
            for (int i = 0; i < group.agents.Length; i++)
            {
                sortedAgents[i] = group.agents[unitIndexes[i]];
                sortedPositions[i] = anchoredPositions[targetIndexes[i]];

                sortedAgents[i].MoveTo(sortedPositions[i], targetFormation.rotation);
            }

            group.agents = sortedAgents;

            unitIndexes.Dispose();
            unitPositions.Dispose();
            targetIndexes.Dispose();
            targetPositions.Dispose();
            
            lastScheduled = Time.time;
        }

        public override void EndMovement()
        {
            anchor.enabled = false;
        }

        void FixedUpdate()
        {
            Rotate(Time.fixedDeltaTime);
        }

        void Update()
        {
            if (Time.time > lastScheduled + interval)
            {
                Schedule();
                lastScheduled = Time.time;
            }
        }

        private void Rotate(float step)
        {
            // Rotate at destination
            if (Vector3.Magnitude(targetFormation.position - anchor.transform.position) < distanceToTargetRotate)
            {
                isRotating = true;
                anchor.transform.rotation = Quaternion.RotateTowards(anchor.transform.rotation, targetFormation.rotation, rotateSpeed * step);
                return;
            }

            float currentAngle = Vector3.Angle(anchor.transform.forward, anchor.velocity);

            // Start rotating
            if (!isRotating && currentAngle > angleTreshold)
            {
                isRotating = true;
                originalSpeed = anchor.speed;
                anchor.speed = originalSpeed * rotatingMoveSpeed;
            }

            // Rotating
            if (anchor.velocity.sqrMagnitude > 0)
            {
                float diff = Vector3.SignedAngle(anchor.transform.forward, anchor.velocity, Vector3.up);
                anchor.transform.Rotate(Vector3.up, Mathf.Clamp(diff, -1f, 1f) * rotateSpeed * step);
            }

            // Rotating is finished
            if (isRotating && currentAngle <= angleTreshold)
            {
                isRotating = false;
                anchor.speed = originalSpeed;
            }
        }

        private void Schedule()
        {
            var currentFormation = new FormationSettings()
            {
                position = anchor.transform.position,
                rotation = anchor.transform.rotation,
                columns = targetFormation.columns,
                distance = targetFormation.distance,
                align = targetFormation.align
            };

            var offset = anchor.remainingDistance < distanceToTargetRotate ? new Vector2(.5f, .5f) : new Vector2(.5f, 0);

            if (anchor.remainingDistance >= distanceToTargetRotate)
            {
                var positions = FormationSettings.GetPositions(currentFormation, group.capacity, group.agentPrefab.size, offset);
                for (int i = 0; i < positions.Length; i++)
                {
                    group.agents[i].MoveTo(positions[i], currentFormation.rotation);
                }
            }
            else
            {
                var positions = FormationSettings.GetPositions(targetFormation, group.capacity, group.agentPrefab.size, offset);
                var fluidPositions = FluidMovement.FluidPositions(group.agentPositions, group.avgPosition, positions,
                    targetFormation.position, targetFormation.columns);
                for (int i = 0; i < fluidPositions.Length; i++)
                {
                    group.agents[i].navMeshAgent.speed = group.agents[i].runSpeed;
                    group.agents[i].MoveTo(fluidPositions[i], targetFormation.rotation);
                }
                Destroy(this);
            }
        }
    }
}