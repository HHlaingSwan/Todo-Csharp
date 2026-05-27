using Grpc.Core;
using GrpcService1.Entities;
using GrpcService1.Repositories;

namespace GrpcService1.Services;

public class TodoService(ILogger<TodoService> logger, TodoRepository repo) : Todo.TodoBase
{
    public override async Task<CreateTodoResponse> CreateTodo(CreateTodoRequest request, ServerCallContext context)
    {
        var entity = await repo.CreateAsync(request.Title);

        logger.LogInformation("Created todo #{Id}: {Title}", entity.Id, request.Title);

        return new CreateTodoResponse { Id = entity.Id };
    }

    public override async Task<GetTodoResponse> GetTodo(GetTodoRequest request, ServerCallContext context)
    {
        var entity = await repo.GetByIdAsync(request.Id);

        if (entity is null)
        {
            throw new RpcException(new Status(StatusCode.NotFound, $"Todo #{request.Id} not found"));
        }

        return new GetTodoResponse { Todo = ToProto(entity) };
    }

    public override async Task<ListTodosResponse> ListTodos(ListTodosRequest request, ServerCallContext context)
    {
        var entities = await repo.GetAllAsync();

        var response = new ListTodosResponse();
        response.Todos.AddRange(entities.Select(ToProto));

        return response;
    }

    public override async Task<UpdateTodoResponse> UpdateTodo(UpdateTodoRequest request, ServerCallContext context)
    {
        TodoEntity entity;

        try
        {
            entity = await repo.UpdateAsync(request.Id, request.Title, request.IsComplete);
        }
        catch (KeyNotFoundException)
        {
            throw new RpcException(new Status(StatusCode.NotFound, $"Todo #{request.Id} not found"));
        }

        logger.LogInformation("Updated todo #{Id}", request.Id);

        return new UpdateTodoResponse { Todo = ToProto(entity) };
    }

    public override async Task<DeleteTodoResponse> DeleteTodo(DeleteTodoRequest request, ServerCallContext context)
    {
        try
        {
            await repo.DeleteAsync(request.Id);
        }
        catch (KeyNotFoundException)
        {
            throw new RpcException(new Status(StatusCode.NotFound, $"Todo #{request.Id} not found"));
        }

        logger.LogInformation("Deleted todo #{Id}", request.Id);

        return new DeleteTodoResponse();
    }

    private static TodoItem ToProto(TodoEntity entity)
    {
        return new TodoItem
        {
            Id = entity.Id,
            Title = entity.Title,
            IsComplete = entity.IsComplete
        };
    }
}
