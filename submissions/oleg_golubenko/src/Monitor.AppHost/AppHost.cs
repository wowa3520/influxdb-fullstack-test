var builder = DistributedApplication.CreateBuilder(args);

builder.AddProject<Projects.Monitor_Api>("monitor-api");

builder.Build().Run();
