// Copyright (c) 2026 Phoenix Contact GmbH & Co. KG
// Licensed under the Apache License, Version 2.0

using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Moryx.AbstractionLayer.Resources.Endpoints.Properties;
using Moryx.AspNetCore;

namespace Moryx.AbstractionLayer.Resources.Endpoints;

public partial class ResourceModificationController
{
    /// <summary>
    /// 404 - No resource exists with the given id.
    /// </summary>
    private ObjectResult ResourceNotFound(long id)
        => Problem().NotFound(
            Strings.ResourceModificationController_ResourceNotFound_Title,
            string.Format(CultureInfo.CurrentCulture,
                Strings.ResourceModificationController_ResourceNotFound_ById_Message, id));

    /// <summary>
    /// 404 - No resource type exists with the given name.
    /// </summary>
    private ObjectResult ResourceTypeNotFound(string type)
        => Problem().NotFound(
            Strings.ResourceModificationController_ResourceTypeNotFound_Title,
            string.Format(CultureInfo.CurrentCulture,
                Strings.ResourceModificationController_ResourceTypeNotFound_Message, type));

    /// <summary>
    /// 404 - The named method does not exist on the resource.
    /// </summary>
    private ObjectResult MethodNotFound(string method, long id)
        => Problem().NotFound(
            Strings.ResourceModificationController_MethodNotFound_Title,
            string.Format(CultureInfo.CurrentCulture,
                Strings.ResourceModificationController_MethodNotFound_Message, method, id));

    /// <summary>
    /// 409 - A resource with the given id already exists.
    /// </summary>
    private ObjectResult ResourceAlreadyExists(long id)
        => Problem().Conflict(
            Strings.ResourceModificationController_ResourceAlreadyExists_Title,
            string.Format(CultureInfo.CurrentCulture,
                Strings.ResourceModificationController_ResourceAlreadyExists_Message, id));

    /// <summary>
    /// 409 - The resource cannot be removed because other resources still reference it.
    /// </summary>
    private ObjectResult ResourceReferenceConflict(long id)
        => Problem().Conflict(
            Strings.ResourceModificationController_ResourceConflict_Title,
            string.Format(CultureInfo.CurrentCulture,
                Strings.ResourceModificationController_ResourceConflict_Message, id));

    /// <summary>
    /// 422 - Method invocation raised an unhandled exception.
    /// </summary>
    private ObjectResult MethodFailed(string method)
        => Problem().UnprocessableContent(
            Strings.ResourceModificationController_MethodFailed_Title,
            string.Format(CultureInfo.CurrentCulture,
                Strings.ResourceModificationController_MethodFailed_Message, method));

    /// <summary>
    /// 400 - Generic invalid argument response used for expected validation errors.
    /// </summary>
    private ObjectResult InvalidArgument()
        => Problem().BadRequest(
            Strings.ResourceModificationController_InvalidArgument_Title,
            Strings.ResourceModificationController_InvalidArgument_Message);
}