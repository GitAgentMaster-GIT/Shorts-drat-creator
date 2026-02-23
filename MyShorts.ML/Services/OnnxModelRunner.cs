using Microsoft.ML.OnnxRuntime;
using Microsoft.ML.OnnxRuntime.Tensors;
using MyShorts.ML.Interfaces;

namespace MyShorts.ML.Services;

public class OnnxModelRunner : IOnnxModelRunner, IDisposable
{
    private InferenceSession? _session;
    private readonly object _lock = new();

    public bool IsModelLoaded => _session != null;

    public Task LoadModelAsync(string modelPath, CancellationToken ct = default)
    {
        return Task.Run(() =>
        {
            lock (_lock)
            {
                _session?.Dispose();
                var options = new SessionOptions
                {
                    GraphOptimizationLevel = GraphOptimizationLevel.ORT_ENABLE_ALL,
                    InterOpNumThreads = Environment.ProcessorCount,
                    IntraOpNumThreads = Environment.ProcessorCount
                };
                _session = new InferenceSession(modelPath, options);
            }
        }, ct);
    }

    public Task<float[]> RunInferenceAsync(float[] inputTensor, int[] dimensions, CancellationToken ct = default)
    {
        return Task.Run(() =>
        {
            if (_session == null)
                throw new InvalidOperationException("No ONNX model loaded. Call LoadModelAsync first.");

            var inputName = _session.InputMetadata.Keys.First();
            var tensor = new DenseTensor<float>(inputTensor, dimensions);
            var inputs = new List<NamedOnnxValue>
            {
                NamedOnnxValue.CreateFromTensor(inputName, tensor)
            };

            using var results = _session.Run(inputs);
            var output = results.First().AsEnumerable<float>().ToArray();
            return output;
        }, ct);
    }

    public void Dispose()
    {
        _session?.Dispose();
        _session = null;
    }
}
