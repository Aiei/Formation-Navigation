using UnityEngine;
using Unity.Profiling;

namespace Formation.Tests
{
    public class PerformanceMetrics : MonoBehaviour
    {
        private ProfilerRecorder _mainThreadTimeRecorder;
        private ProfilerRecorder _gcAllocRecorder;

        // Metrics storage
        public float averageFrameTime;
        public float peakFrameTime;
        public long totalGCAlloc;

        private int sampleCount;
        private float frameTimeSum;

        void OnEnable()
        {
            _mainThreadTimeRecorder = ProfilerRecorder.StartNew(ProfilerCategory.Internal, "Main Thread", 15);
            _gcAllocRecorder = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC.Alloc");
        }

        void OnDisable()
        {
            _mainThreadTimeRecorder.Dispose();
            _gcAllocRecorder.Dispose();
        }

        void Update()
        {
            float frameTime = _mainThreadTimeRecorder.LastValue * 1e-6f; // Convert to ms
            
            frameTimeSum += frameTime;
            sampleCount++;
            averageFrameTime = frameTimeSum / sampleCount;
            peakFrameTime = Mathf.Max(peakFrameTime, frameTime);
            totalGCAlloc += _gcAllocRecorder.LastValue;
        }

        public PerformanceReport GenerateReport()
        {
            return new PerformanceReport
            {
                AverageFrameTimeMs = averageFrameTime,
                PeakFrameTimeMs = peakFrameTime,
                AverageFPS = 1000f / averageFrameTime,
                TotalGCAllocKB = totalGCAlloc / 1024f,
                SampleCount = sampleCount
            };
        }
    }

    public struct PerformanceReport
    {
        public float AverageFrameTimeMs;
        public float PeakFrameTimeMs;
        public float AverageFPS;
        public float TotalGCAllocKB;
        public int SampleCount;
    }
}