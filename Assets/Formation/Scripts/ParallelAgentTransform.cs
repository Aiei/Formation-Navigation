using System.Collections.Generic;
using Unity.Collections;
using Unity.Jobs;
using UnityEngine;
using UnityEngine.Jobs;

namespace Formation
{
    public class ParallelAgentTransform : MonoBehaviour
    {
        [HideInInspector]
        public List<Agent> agents;
        
        private Transform[] _transforms;
        private NativeArray<Vector3> _velocities;
        private TransformAccessArray _transformAccessArray;
        private bool _waitingForJob;
        private JobHandle _handle;
        
        void Awake()
        {
            _waitingForJob = false;
            agents = new List<Agent>();
        }

        void Update()
        {
            if (agents is not { Count: > 0 }) return;
            
            if (_waitingForJob && _handle.IsCompleted)
            {
                _handle.Complete();
                foreach (var agent in agents)
                {
                    agent.navMeshAgent.nextPosition = transform.position;
                }
                
                _waitingForJob = false;
            }

            if (!_waitingForJob)
            {
                Schedule(Time.deltaTime);
                _waitingForJob = true;
            }
        }
        
        private void Schedule(float delta)
        {
            if (_transforms == null || _transforms.Length != agents.Count)
            {
                _transforms = new Transform[agents.Count];
                _velocities = new NativeArray<Vector3>(agents.Count, Allocator.Persistent);
                
                for (int i = 0; i < agents.Count; i++)
                {
                    _transforms[i] = agents[i].transform;
                    _velocities[i] = agents[i].navMeshAgent.desiredVelocity;
                }
                
                _transformAccessArray = new TransformAccessArray(_transforms);
            }
            
            for (int i = 0; i < agents.Count; i++)
            {
                _transforms[i] = agents[i].transform;
                _velocities[i] = agents[i].navMeshAgent.desiredVelocity;
            }
            
            _transformAccessArray.SetTransforms(_transforms);
            
            var job = new ParallelAgentTransformJob()
            {
                delta = delta,
                velocities = _velocities,
            };
            
            _handle = job.ScheduleByRef(_transformAccessArray);
        }
    }

    public struct ParallelAgentTransformJob : IJobParallelForTransform
    {
        [ReadOnly]
        public NativeArray<Vector3> velocities;
        
        public float delta;
        
        public void Execute(int index, TransformAccess transform)
        {
            if (!(velocities[index].magnitude > 0.1f)) return;
            transform.position += velocities[index] * delta;
            var rot = Quaternion.LookRotation(velocities[index]);
            transform.rotation = Quaternion.Slerp(transform.rotation, rot, delta * 5f);
        }
    }
}