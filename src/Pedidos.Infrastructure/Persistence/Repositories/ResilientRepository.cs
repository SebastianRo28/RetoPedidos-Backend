using Polly;
using Polly.Registry;
using Pedidos.Infrastructure.Resilience;

namespace Pedidos.Infrastructure.Persistence.Repositories;


internal abstract class ResilientRepository(ResiliencePipelineProvider<string> pipelineProvider)
{
    private readonly ResiliencePipeline _pipeline = pipelineProvider.GetPipeline(ResiliencePipelines.Database);

    protected Task<T> ExecuteAsync<T>(Func<CancellationToken, Task<T>> operation, CancellationToken ct) =>
        _pipeline.ExecuteAsync(static async (op, token) => await op(token), operation, ct).AsTask();
}
