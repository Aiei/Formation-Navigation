using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Formation
{
    public class FormationCreator : MonoBehaviour
    {
        [Header("Setup")]
        
        [Tooltip("Camera that looks at the ground where the group standing.")]
        public Camera playerCamera;

        [Tooltip("Group to be moved by this.")]
        public AgentGroup group;
        
        [Tooltip("Ground layer for cursor position")]
        public LayerMask groundLayer;
        
        [Header("Formation Settings")]
        
        [Tooltip("Distance between units")]
        public Vector3 unitDistance;

        [Tooltip("Default columns")] 
        public int defaultColumns;

        [HideInInspector] public int[] columns;

        [HideInInspector] public int[] rows;
        
        /// <summary>
        /// Result of positions in created formation
        /// </summary>
        [HideInInspector]
        public Vector3[] positions;
        
        /// <summary>
        /// Created formation settings
        /// </summary>
        public FormationSettings currentFormationSettings;
        
        private bool _adjusting;
        
        private Vector3 _startPosition;

        private Vector3 unitSize;
        
        // Formation creation job
        private JobHandle _createFormationJob;
        private bool creatingFormation;
        private NativeArray<int> _columns;
        private NativeArray<int> _rows;
        private NativeArray<float3> _positions;

        //
        private NativeArray<float3> _unitTargets;

        private GroupFormation _groupFormation;

        void Awake()
        {
            _adjusting = false;
            unitSize = group.agentPrefab.size;
            
            currentFormationSettings = new FormationSettings()
            {
                position = Vector3.zero,
                rotation = Quaternion.identity,
                columns = defaultColumns,
                distance = unitDistance,
                align = .5f
            };
            creatingFormation = false;

            _groupFormation = group.GetComponent<GroupFormation>();
        }

        void Update()
        {
            if (Mouse.current.rightButton.wasPressedThisFrame && !_adjusting)
            {
                _adjusting = true;
                InitialFormation();
            }

            if (_adjusting)
            {
                if (Mouse.current.rightButton.isPressed)
                {
                    AdjustFormation();
                }
                else // Right button released
                {
                    _adjusting = false;
                    _groupFormation.MoveTo(currentFormationSettings, positions);
                }
            }

            if (creatingFormation)
            {
                TryGetFormation();
            }
        }

        private void InitialFormation()
        {
            _startPosition = GetPointerGroundPosition();
            Vector3 direction = _startPosition - group.avgPosition;
            direction.y = 0;
            Quaternion rotation = Quaternion.LookRotation(direction);
            
            currentFormationSettings.position = _startPosition;
            currentFormationSettings.rotation = rotation;
            
            CreateFormation(currentFormationSettings, group.agents.Length);
        }
        
        private void AdjustFormation()
        {
            Vector3 cursorPosition = GetPointerGroundPosition();
            
            Vector3 distancePerUnit = unitSize + unitDistance;
            
            // position is the middle between cursor position and start position.
            //Vector3 currentPosition = Vector3.Lerp(startPosition, cursorPosition, .5f);
            
            float dragDistance = Vector3.Distance(_startPosition, cursorPosition);
            
            // Only shape after certain distance
            if (dragDistance > distancePerUnit.x)
            {
                // Limit drag distance based on how many units can be in a row
                dragDistance = Mathf.Clamp(dragDistance, 0, distancePerUnit.x * group.agents.Length);
                Vector3 dragDirection = Vector3.Normalize(cursorPosition - _startPosition);
                
                // Round up amount of rows and columns
                int columns = Mathf.FloorToInt(dragDistance / distancePerUnit.x) + 1;
                int rows = group.agents.Length / columns + 1;
                
                // Rotate direction -90 degree so that as cursor dragged to the right, direction is set as forward
                Quaternion rotation = Quaternion.LookRotation(Quaternion.Euler(0, -90, 0) * dragDirection);
                Vector3 currentPosition = _startPosition + dragDirection * (dragDistance * .5f);
                
                // Ofsset to the back to make the cursor right at the front row
                currentPosition += rotation * Vector3.back * (rows * distancePerUnit.z * 0.5f);
                
                currentFormationSettings.position = currentPosition;
                currentFormationSettings.rotation = rotation;
                currentFormationSettings.columns = columns;
                
                CreateFormation(currentFormationSettings, group.agents.Length);
            }
        }
        
        private Vector3 GetPointerGroundPosition()
        {
            Ray ray = playerCamera.ScreenPointToRay(Mouse.current.position.value);
            Vector3 groundPosition = Vector3.zero;
            if (Physics.Raycast(ray, out RaycastHit hit, 100f, groundLayer.value))
                groundPosition = hit.point;
            groundPosition.y = 0;
            return groundPosition;
        }
        
        private void CreateFormation(FormationSettings formationSettings, int capacity)
        {
            if (creatingFormation) // Wait for previous creation to finish
                return;
            
            _columns = new NativeArray<int>(capacity, Allocator.TempJob);
            _rows = new NativeArray<int>(capacity, Allocator.TempJob);
            _positions = new NativeArray<float3>(capacity, Allocator.TempJob);
            
            var f = new GetFormationPositionsJob()
            {
                position = formationSettings.position,
                rotation = formationSettings.rotation,
                columns = formationSettings.columns,
                capacity = capacity,
                unitSize = new float2(unitSize.x, unitSize.z),
                unitDistance = new float2(formationSettings.distance.x, formationSettings.distance.z),
                align = formationSettings.align,
                offset = new float2(.5f, .5f),
                resultColumns = _columns,
                resultRows = _rows,
                resultPositions = _positions
            };
            _createFormationJob = f.Schedule();
            creatingFormation = true;
        }
        
        private void TryGetFormation(bool forceComplete = false)
        {
            if (!forceComplete && !_createFormationJob.IsCompleted)
                return;
            
            _createFormationJob.Complete();

            columns = new int[_positions.Length];
            rows = new int[_positions.Length];
            positions = new Vector3[_positions.Length];
            for (int i = 0; i < _positions.Length; i++)
            {
                columns[i] = _columns[i];
                rows[i] = _rows[i];
                positions[i] = new Vector3(_positions[i].x, _positions[i].y, _positions[i].z);
            }
            
            _columns.Dispose();
            _rows.Dispose();
            _positions.Dispose();
            
            creatingFormation = false;
        }
    }
}