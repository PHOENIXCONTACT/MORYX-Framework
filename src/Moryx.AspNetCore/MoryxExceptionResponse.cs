// Copyright (c) 2026 Phoenix Contact GmbH & Co. KG
// Licensed under the Apache License, Version 2.0
using Microsoft.AspNetCore.Mvc;

namespace Moryx.AspNetCore;

// TODO: Remove this class once all controllers have been migrated to use
// ProblemDetails together with `AddMoryxProblemDetails` (which attaches the
// correlatable traceId). Still referenced by several controllers across
// the solution.
public class MoryxExceptionResponse : ProblemDetails
{
    public string Exception { get; set; }
}
