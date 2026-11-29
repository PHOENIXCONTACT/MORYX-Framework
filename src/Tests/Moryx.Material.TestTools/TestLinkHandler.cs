// Copyright (c) 2026 Phoenix Contact GmbH & Co. KG
// Licensed under the Apache License, Version 2.0

using Moryx.Material.Linking;

namespace Moryx.Material.TestTools;

/// <summary>
/// Handler recording the linking protocol. Applies a <see cref="ManagedTestReference"/> by default.
/// </summary>
public sealed class TestLinkHandler : ILinkHandler<TestReference>
{
    public List<string> Calls { get; } = [];

    public List<LinkingRequest<TestReference>> Requests { get; } = [];

    public Func<LinkingRequest<TestReference>, Task<LinkingResponse<TestReference>>>? Validate { get; set; }

    public Exception? AppliedException { get; set; }

    public TestReference? ReferenceDuringAppliedPhase { get; private set; }

    public Task<LinkingResponse<TestReference>> ValidateAsync(IMaterialContainer container, LinkingRequest<TestReference> request,
        CancellationToken cancellationToken)
    {
        Calls.Add("validate");
        Requests.Add(request);
        return Validate?.Invoke(request) ?? Task.FromResult(new LinkingResponse<TestReference>(new ValidationContext(),
            request.Target is null ? null : new ManagedTestReference(request.Target.Key)));
    }

    public Task OnAppliedAsync(IMaterialContainer container, LinkingRequest<TestReference> request,
        LinkingResponse<TestReference> response, CancellationToken cancellationToken)
    {
        Calls.Add("applied");
        ReferenceDuringAppliedPhase = ((LinkedTestContainer)container).First.Reference;
        return AppliedException is null ? Task.CompletedTask : Task.FromException(AppliedException);
    }
}
