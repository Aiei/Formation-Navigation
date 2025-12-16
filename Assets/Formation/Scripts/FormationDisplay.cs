using System.Collections.Generic;
using DesignPatterns.ObjectPool;
using UnityEngine;

namespace Formation
{
    [RequireComponent(typeof(ObjectPool))]
    [RequireComponent(typeof(FormationCreator))]
    public class FormationDisplay : MonoBehaviour
    {
        private FormationCreator formationCreator;

        private ObjectPool pool;

        private List<PooledObject> markers;

        private void Awake()
        {
            formationCreator = GetComponent<FormationCreator>();
            pool = GetComponent<ObjectPool>();
            markers = new List<PooledObject>();
        }

        private void LateUpdate()
        {
            foreach (var m in markers)
            {
                m.Release();
            }
            markers.Clear();

            foreach (var pos in formationCreator.positions)
            {
                var marker = pool.GetPooledObject();
                marker.transform.position = pos + Vector3.up * .1f;
                var rotation = formationCreator.currentFormationSettings.rotation;
                rotation *= Quaternion.AngleAxis(90, Vector3.right);
                marker.transform.rotation = rotation;
                markers.Add(marker);
            }
        }
    }
}