// Copyright (c) 2026 Phoenix Contact GmbH & Co. KG
// Licensed under the Apache License, Version 2.0

using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;

namespace Moryx.AspNetCore;

/// <summary>
/// MORYX ProblemDetails setup: attaches a correlatable <c>traceId</c> to every
/// problem details response so client errors can be matched to server log entries.
/// </summary>
public static class ProblemDetailsExtensions
{
    /// <summary>
    /// Key under which the trace id is stored in <see cref="ProblemDetails.Extensions"/>.
    /// </summary>
    public const string TraceIdExtensionKey = "traceId";

    /// <summary>
    /// Registers ProblemDetails and appends the current request's trace id to every
    /// generated problem response. The trace id is taken from the current W3C
    /// <see cref="Activity"/>, falling back to <c>HttpContext.TraceIdentifier</c>.
    /// </summary>
    public static IServiceCollection AddMoryxProblemDetails(this IServiceCollection services)
    {
        services.AddProblemDetails(options =>
        {
            options.CustomizeProblemDetails = context =>
            {
                context.ProblemDetails.Extensions[TraceIdExtensionKey] =
                    Activity.Current?.TraceId.ToString()
                    ?? context.HttpContext?.TraceIdentifier
                    ?? string.Empty;
                context.ProblemDetails.Instance ??= context.HttpContext?.Request?.Path.Value;
            };
        });
        return services;
    }
}