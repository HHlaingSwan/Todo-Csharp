# GrpcService1 — Full Project Guide

A step-by-step guide to understanding this **gRPC + Blazor Interactive Server** Todo application built with .NET 10.

---

## Table of Contents

1. [Project Overview](#1-project-overview)
2. [Architecture Overview](#2-architecture-overview)
3. [Folder Structure](#3-folder-structure)
4. [Prerequisites](#4-prerequisites)
5. [Step-by-Step Deep Dive](#5-step-by-step-deep-dive)
   - [5.1 Entity Layer](#51-entity-layer)
   - [5.2 Database Context](#52-database-context)
   - [5.3 Repository Layer](#53-repository-layer)
   - [5.4 gRPC Service Layer](#54-grpc-service-layer)
   - [5.5 Blazor UI Layer](#55-blazor-ui-layer)
   - [5.6 Entry Point (Program.cs)](#56-entry-point-programcs)
6. [Data Flow: CRUD Walkthrough](#6-data-flow-crud-walkthrough)
7. [How gRPC Works in This Project](#7-how-grpc-works-in-this-project)
8. [How Blazor Interactive Server Works](#8-how-blazor-interactive-server-works)
9. [How to Run](#9-how-to-run)
10. [Common Issues & Troubleshooting](#10-common-issues--troubleshooting)

---

## 1. Project Overview

This is a **Todo List application** built with:

| Technology | Purpose |
|---|---|
| **.NET 10** | Runtime / framework |
| **gRPC** | API backend (remote procedure calls) |
| **Blazor Interactive Server** | Frontend UI (real-time via SignalR) |
| **Entity Framework Core** | Database access (ORM) |
| **PostgreSQL** | Database |

The app lets you **Create, Read, Update, and Delete** (CRUD) todo items through a web browser, while exposing the same functionality through a gRPC API.

---

## 2. Architecture Overview

The application follows a **layered architecture**:

```
┌─────────────────────────────────────────────────────────────┐
│                    Browser (User)                            │
├─────────────────────────────────────────────────────────────┤
│                   Blazor UI Layer                            │
│             (Todo.razor, Home.razor, etc.)                   │
├─────────────────────────────────────────────────────────────┤
│                   gRPC Service Layer                         │
│                  (TodoService.cs)                            │
├─────────────────────────────────────────────────────────────┤
│                  Repository Layer                            │
│                (TodoRepository.cs)                           │
├─────────────────────────────────────────────────────────────┤
│              Data / Entity Framework Layer                   │
│               (TodoDbContext.cs)                             │
├─────────────────────────────────────────────────────────────┤
│                    PostgreSQL                                │
└─────────────────────────────────────────────────────────────┘
```

**Flow of a request:**
1. User clicks a button in the browser
2. Blazor sends the event to the server via **SignalR** (WebSocket)
3. The Blazor component calls **TodoRepository** directly
4. The repository uses **Entity Framework Core** to query PostgreSQL
5. The result flows back up through the same layers

> The **gRPC service** is a parallel API — it lets external apps (mobile, other servers) call the same CRUD operations without going through the browser UI.

---

## 3. Folder Structure

```
GrpcService1/
│
├── Entities/              # Domain models (plain C# classes)
│   └── TodoEntity.cs
│
├── Data/                  # Database context + EF Core configuration
│   └── TodoDbContext.cs
│
├── Repositories/          # Data access logic (queries + commands)
│   └── TodoRepository.cs
│
├── Services/              # gRPC service handlers
│   └── TodoService.cs
│
├── Protos/                # gRPC protocol definitions (.proto files)
│   └── todo.proto
│
├── Components/            # Blazor UI components
│   ├── _Imports.razor     # Shared @using directives
│   ├── App.razor          # Root HTML + script references
│   ├── Routes.razor       # URL routing configuration
│   ├── Layout/
│   │   └── MainLayout.razor
│   └── Pages/
│       ├── Home.razor     # Welcome page
│       └── Todo.razor     # Todo list CRUD page
│
├── wwwroot/               # Static files (CSS, etc.)
│   └── app.css
│
├── Program.cs             # Application entry point (startup)
├── GrpcService1.csproj    # Project file (packages, settings)
├── Migrations/            # EF Core database migrations
├── Dockerfile             # Docker build instructions
├── appsettings.json       # Configuration
└── docs/
    └── guide.md           # This file
```

---

## 5. Step-by-Step Deep Dive

### 5.1 Entity Layer

**File:** `Entities/TodoEntity.cs`

```csharp
namespace GrpcService1.Entities;

public class TodoEntity
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public bool IsComplete { get; set; }
}
```

This is a **Plain Old CLR Object (POCO)** — a simple C# class with no special attributes or base classes. It represents a row in the `Todos` database table.

| Property | Type | Purpose |
|---|---|---|
| `Id` | `int` | Primary key (auto-generated by PostgreSQL) |
| `Title` | `string` | What needs to be done |
| `IsComplete` | `bool` | Whether the task is done |

**Why put entities in their own folder?** Separation of concerns. The entity is a pure data model with no database or UI dependencies. It can be referenced by all layers without creating circular dependencies.

---

### 5.2 Database Context

**File:** `Data/TodoDbContext.cs`

```csharp
using GrpcService1.Entities;
using Microsoft.EntityFrameworkCore;

namespace GrpcService1.Data;

public class TodoDbContext(DbContextOptions<TodoDbContext> options) : DbContext(options)
{
    public DbSet<TodoEntity> Todos => Set<TodoEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<TodoEntity>(entity =>
        {
            entity.ToTable("Todos");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Title).HasMaxLength(200).IsRequired();
            entity.HasIndex(e => e.Title, "IX_Todos_Title");
            entity.HasIndex(e => e.IsComplete, "IX_Todos_IsComplete");
        });
    }
}
```

**Key concepts:**

- **`DbContext`** — The bridge between your C# code and the database. It tracks changes, executes queries, and manages connections.
- **`DbSet<TodoEntity>`** — Represents the `Todos` table. Querying this property generates SQL queries.
- **`OnModelCreating`** — Configures the database schema (table name, keys, column types, indexes).
- **Primary constructor** (`DbContextOptions<TodoDbContext> options`) — A .NET 12+ feature where constructor parameters are available directly.

**What the configuration does:**
- Maps to table `"Todos"`
- Sets `Id` as primary key
- Limits `Title` to 200 characters, required (NOT NULL)
- Creates indexes on `Title` and `IsComplete` for faster lookups

---

### 5.3 Repository Layer

**File:** `Repositories/TodoRepository.cs`

```csharp
public class TodoRepository(TodoDbContext db)
{
    public async Task<List<TodoEntity>> GetAllAsync() { ... }
    public async Task<TodoEntity?> GetByIdAsync(int id) { ... }
    public async Task<TodoEntity> CreateAsync(string title) { ... }
    public async Task<TodoEntity> UpdateAsync(int id, string title, bool isComplete) { ... }
    public async Task DeleteAsync(int id) { ... }
}
```

**What is a Repository?** A pattern that wraps data access logic. Instead of writing EF Core queries everywhere, all database operations live in one place.

**Why use it?**
- **Reusability** — Both the gRPC service and the Blazor page can use the same methods.
- **Testability** — You can mock the repository in unit tests.
- **Consistency** — All queries follow the same pattern.

**Method breakdown:**

| Method | What it does |
|---|---|
| `GetAllAsync()` | Returns every todo from the database |
| `GetByIdAsync(id)` | Finds one todo by ID (returns `null` if not found) |
| `CreateAsync(title)` | Creates a new todo, saves, returns it with generated `Id` |
| `UpdateAsync(id, title, isComplete)` | Finds, modifies, saves, returns the updated todo |
| `DeleteAsync(id)` | Finds and removes a todo |

**Error handling:** `UpdateAsync` and `DeleteAsync` throw `KeyNotFoundException` if the todo doesn't exist. The calling layer (gRPC service) catches this and converts it to the appropriate error response.

---

### 5.4 gRPC Service Layer

This layer has two files that work together:

#### 5.4.1 Protocol Definition

**File:** `Protos/todo.proto`

```protobuf
syntax = "proto3";
package todo;

service Todo {
  rpc CreateTodo (CreateTodoRequest) returns (CreateTodoResponse);
  rpc GetTodo (GetTodoRequest) returns (GetTodoResponse);
  rpc ListTodos (ListTodosRequest) returns (ListTodosResponse);
  rpc UpdateTodo (UpdateTodoRequest) returns (UpdateTodoResponse);
  rpc DeleteTodo (DeleteTodoRequest) returns (DeleteTodoResponse);
}
```

**This is the contract** for the gRPC API. It defines:
- A **service** called `Todo` with 5 RPC methods (one per CRUD operation)
- **Request** and **Response** messages for each method
- Data types: `string`, `int32`, `bool`, and repeated fields (arrays)

The `.proto` file is compiled at build time into C# code (classes like `CreateTodoRequest`, `Todo.TodoBase`, etc.).

#### 5.4.2 Service Implementation

**File:** `Services/TodoService.cs`

```csharp
public class TodoService(ILogger<TodoService> logger, TodoRepository repo) : Todo.TodoBase
{
    public override async Task<CreateTodoResponse> CreateTodo(CreateTodoRequest request, ...)
    {
        var entity = await repo.CreateAsync(request.Title);
        logger.LogInformation("Created todo #{Id}: {Title}", entity.Id, request.Title);
        return new CreateTodoResponse { Id = entity.Id };
    }
    // ... more methods
}
```

**Key points:**

- Inherits from **`Todo.TodoBase`** — the auto-generated base class from the `.proto` file.
- Each `override` method handles one gRPC call.
- The service **delegates** to `TodoRepository` — it doesn't touch the database directly.
- Uses **structured logging** (`logger.LogInformation`) for observability.
- Converts domain exceptions (`KeyNotFoundException`) into gRPC errors (`RpcException`).

---

### 5.5 Blazor UI Layer

#### 5.5.1 App.razor (Root)

```html
<!DOCTYPE html>
<html>
<head>
    <base href="/" />
    <HeadOutlet />
</head>
<body>
    <Routes @rendermode="new InteractiveServerRenderMode()" />
    <script src="_framework/blazor.web.js"></script>
</body>
</html>
```

**What each part does:**
- **`<base href="/" />`** — Tells the browser all URLs are relative to the root.
- **`<HeadOutlet />`** — Renders `<title>` and other `<head>` elements set by pages.
- **`<Routes @rendermode="..." />`** — Renders the matched page component **interactively** (see below).
- **`<script src="_framework/blazor.web.js"></script>`** — Loads the Blazor client script that sets up the SignalR connection.

**Why `@rendermode="new InteractiveServerRenderMode()"`?** In .NET 8+ Blazor Web Apps, components are **statically rendered** by default (plain HTML, no event handling). Adding `InteractiveServerRenderMode` makes them **interactive** — clicking a button actually runs your C# code on the server.

#### 5.5.2 Todo.razor (The CRUD Page)

**File:** `Components/Pages/Todo.razor`

The page is split into two sections:

**Markup (HTML):**
- An input + "Add" button for creating todos
- A loading/error/info message area
- A table listing all todos with Edit/Delete buttons

**Code (C#):**
- Private fields hold state (`_todos`, `_newTitle`, etc.)
- `OnInitializedAsync()` loads data when the page first opens
- Each method handles one user action (Create, ToggleComplete, Edit, Delete)

**Error handling pattern:**
```csharp
try { ... }
catch (Exception ex) { _errorMessage = $"Failed: {ex.Message}"; }
finally { _isLoading = false; }
```
Without this, an exception would crash the entire SignalR connection.

---

### 5.6 Entry Point (Program.cs)

**File:** `Program.cs`

The startup file is organized into clear sections:

| Section | Code | Purpose |
|---|---|---|
| 1 | `builder.Services.AddGrpc()` | Registers gRPC infrastructure |
| 2 | `builder.Services.AddRazorComponents().AddInteractiveServerComponents()` | Registers Blazor Server components |
| 3 | `builder.Services.AddDbContext<TodoDbContext>(...)` | Configures EF Core + PostgreSQL connection |
| 4 | `builder.Services.AddScoped<TodoRepository>()` | Registers repository (new instance per request) |
| 5 | `var app = builder.Build()` | Builds the pipeline |
| 6 | `db.Database.Migrate()` | Auto-runs pending migrations on startup |
| 7 | `app.UseStaticFiles()` | Serves `wwwroot/` files |
| 8 | `app.UseAntiforgery()` | Protects against CSRF attacks |
| 9 | `app.MapGrpcService<TodoService>()` | Maps gRPC endpoints |
| 10 | `app.MapRazorComponents<App>().AddInteractiveServerRenderMode()` | Maps Blazor endpoints |

**Why `AddScoped<TodoRepository>()`?** Scoped means one instance per HTTP request (or per Blazor circuit). This is correct because `TodoDbContext` is also scoped — they share the same lifetime.

---

## 6. Data Flow: CRUD Walkthrough

### Creating a Todo

```
1. User types "Buy milk" in the input box
2. User clicks "Add" button
3. Blazor calls CreateTodo() in Todo.razor
4. Todo.razor calls Repo.CreateAsync("Buy milk")
5. TodoRepository creates a new TodoEntity and calls SaveChangesAsync()
6. EF Core translates this to: INSERT INTO "Todos" ("Title", "IsComplete") VALUES ('Buy milk', false)
7. PostgreSQL executes the INSERT, generates an ID
8. The new entity (with ID) is returned back through each layer
9. Todo.razor clears the input and reloads the list
10. The UI updates with the new todo visible
```

### Reading All Todos

```
1. Page loads -> OnInitializedAsync() -> LoadTodos()
2. LoadTodos calls Repo.GetAllAsync()
3. Repository calls db.Todos.ToListAsync()
4. EF Core translates to: SELECT * FROM "Todos"
5. Results flow back up to the UI
6. The @foreach loop renders each todo as a table row
```

### Updating a Todo (Toggle Complete)

```
1. User checks a checkbox
2. ToggleComplete(todo, true) is called
3. Repo.UpdateAsync(id, title, isComplete) runs
4. EF Core: UPDATE "Todos" SET "Title" = ..., "IsComplete" = true WHERE "Id" = ...
5. UI updates the checkbox state
```

### Deleting a Todo

```
1. User clicks "Delete" on a row
2. DeleteTodo(id) is called
3. Repo.DeleteAsync(id) runs
4. EF Core: DELETE FROM "Todos" WHERE "Id" = ...
5. List is reloaded, the todo disappears from the UI
```

---

## 7. How gRPC Works in This Project

gRPC is a high-performance RPC (Remote Procedure Call) framework. Here's how it works in this project:

1. **Define a contract** (`Protos/todo.proto`) — describes the service, methods, and message types.
2. **Generate code** — The `.proto` file is compiled at build time into C# classes.
3. **Implement the service** (`Services/TodoService.cs`) — inherits from `Todo.TodoBase` and overrides each method.
4. **Register the service** (`Program.cs: MapGrpcService<TodoService>()`).
5. **External clients** can call the gRPC endpoints using any language (C#, Go, Python, etc.) by referencing the same `.proto` file.

**HTTP/2 is required** — gRPC uses HTTP/2 for multiplexed, low-latency communication.

**To test the gRPC API**, use a tool like [gRPCurl](https://github.com/grpc/grpccurl) or [Postman](https://www.postman.com/).

---

## 8. How Blazor Interactive Server Works

Blazor Interactive Server runs your C# component code **on the server**, not in the browser.

```
Browser                          Server
───────                          ──────
HTML + CSS ◄──── SignalR ────►  Blazor Component
  (rendered)      ▲              (C# code running)
                  │
              WebSocket
            (persistent)
```

**The flow:**
1. Browser loads the page → Blazor sends initial HTML
2. `blazor.web.js` establishes a **SignalR** (WebSocket) connection to the server
3. User clicks "Add" → event is sent over the WebSocket
4. Server runs `CreateTodo()` → database operation → new HTML is computed
5. Server sends only the **UI diffs** (changes) back over the WebSocket
6. Browser updates the DOM without a full page reload

**Advantages:**
- C# code stays on the server (no downloading .NET to the browser)
- Full access to server resources (database, file system) without building a separate API
- UI updates are tiny (only the changed parts are sent)

**Disadvantages:**
- Requires a persistent WebSocket connection
- Higher server load (each connected user holds server memory)
- Latency depends on network quality

---

## 9. How to Run

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- [PostgreSQL](https://www.postgresql.org/download/) running locally
- A database called `todoapp` with user `todoapp` / password `todoapp123`

### Setup PostgreSQL

```bash
# Create the database and user (if not already done)
psql -U postgres
CREATE DATABASE todoapp;
CREATE USER todoapp WITH PASSWORD 'todoapp123';
GRANT ALL PRIVILEGES ON DATABASE todoapp TO todoapp;
\q
```

### Run the App

```bash
cd GrpcService1/GrpcService1
dotnet run
```

The app will be available at:
- **Blazor UI:** `http://localhost:5202`
- **gRPC API:** `http://localhost:5202` (via gRPC protocol)

### Apply Migrations

Migrations are applied **automatically on startup** (see `Program.cs` section 6). If you make model changes:

```bash
dotnet ef migrations add MigrationName
```

---

## 10. Common Issues & Troubleshooting

### "Cannot connect to PostgreSQL"

- Ensure PostgreSQL is running: `pg_isready`
- Check the connection string in `Program.cs`
- Verify the database and user exist

### "blazor.web.js 404 (Not Found)"

- Ensure `app.UseStaticFiles()` is in `Program.cs` (required to serve framework assets)
- The app must use the correct script: `_framework/blazor.web.js` (not `blazor.server.js`)

### "Button clicks don't do anything"

- The `@rendermode="new InteractiveServerRenderMode()"` on `<Routes>` is **required**.
- Without it, components render as static HTML with no interactivity.
- Check `Components/App.razor` for the render mode.

### "Add button shows error / page crashes"

- The `Todo.razor` component now includes `try/catch` blocks — errors show as red alert messages instead of crashing.
- Check the PostgreSQL connection and the database state.

### "Port 5202 is already in use"

- Change the port in `Properties/launchSettings.json` or the `appsettings.json`.

---

## Quick Reference: Namespaces

| Namespace | Contains |
|---|---|
| `GrpcService1.Entities` | `TodoEntity` |
| `GrpcService1.Data` | `TodoDbContext` |
| `GrpcService1.Repositories` | `TodoRepository` |
| `GrpcService1.Services` | `TodoService` |
| `GrpcService1.Components` | Blazor components |
| `GrpcService1.Components.Pages` | Page components |
| `GrpcService1.Components.Layout` | Layout components |

---

## Summary

You now have:

- A **clean folder structure** with clear separation of concerns
- **Entities**, **Data**, **Repositories**, **Services**, and **UI** in their own folders
- A working **CRUD app** with both a **gRPC API** and a **Blazor UI**
- **Error handling** at every layer
- **Documentation** explaining how every piece works

Happy coding! 🚀
