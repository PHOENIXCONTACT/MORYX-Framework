// Copyright (c) 2026 Phoenix Contact GmbH & Co. KG
// Licensed under the Apache License, Version 2.0
using Microsoft.AspNetCore.Mvc;

namespace Moryx.AspNetCore;

// TODO: Remove this class in next major
public class MoryxExceptionResponse : ProblemDetails
{
    public string Exception { get; set; }
}