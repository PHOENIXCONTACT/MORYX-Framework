// Copyright (c) 2026 Phoenix Contact GmbH & Co. KG
// Licensed under the Apache License, Version 2.0

#pragma warning disable CS8618 // Non-nullable field must contain a non-null value when exiting constructor. Consider declaring as nullable.

using System.Drawing;
using Moryx.Tests.Workplans;
using Moryx.Workplans.WorkplanSteps;
using NUnit.Framework;

namespace Moryx.Workplans.Editing.Tests;

[TestFixture]
public class WorkplanEditingSessionTests
{
    /// <summary>
    /// Tests for WorkplanEditingSession
    /// </summary>

    private WorkplanEditingSession _editingSession;
    private WorkplanDummy _workplan;

    [SetUp]
    public void SetUp()
    {
        //Arrange
        _workplan = new WorkplanDummy();
        _editingSession = new WorkplanEditingSession(_workplan);
    }

    [Test(Description = "Check if the Connector gets removed when trying to create a duplicate connection")]
    public void StartConnectorExistsAfterConnectingAgain()
    {
        // Act
        _editingSession.Connect(_workplan.StartConnector, 0, _workplan.StepA, 0);

        // Assert
        Assert.That(_workplan.Connectors.Any(c => c.Classification.Equals(_workplan.StartConnector.Classification)));
    }
    [Test(Description = "Check if start gets replaced when connecting start somewhere else")]
    public void StartConnectorGetsReplaced()
    {
        //Act
        _editingSession.Connect(_workplan.StartConnector, 0, _workplan.StepC, 0);
        _editingSession.Connect(_workplan.StartConnector, 0, _workplan.StepA, 0);

        //Assert
        Assert.That(HasLoseConnectors(_workplan), Is.False);
        Assert.That(_workplan.StepC.Inputs[0], Is.EqualTo(_workplan.StepA.Outputs[0]));
        Assert.That(_workplan.StepC.Inputs[0], Is.EqualTo(_workplan.StepB.Outputs[0]));
    }

    [Test(Description = "Check that the connections do not get changed when connecting somewhere else and connecting back again")]
    public void ConnectionSwitchesOverAndBack()
    {
        // Act
        _editingSession.Connect(_workplan.StepA, 1, _workplan.StepC, 0);

        //Assert
        Assert.That(_workplan.StepB.Inputs[0], Is.Null);
        Assert.That(HasLoseConnectors(_workplan), Is.False);

        // Act
        _editingSession.Connect(_workplan.StepA, 1, _workplan.StepB, 0);

        //Assert
        Assert.That(HasLoseConnectors(_workplan), Is.False);
        Assert.That(_workplan.StepC.Inputs[0], Is.EqualTo(_workplan.StepA.Outputs[0]));
        Assert.That(_workplan.StepC.Inputs[0], Is.EqualTo(_workplan.StepB.Outputs[0]));
    }

    [Test(Description = "Nothing should change when trying to establish a connection that already exists")]
    public void ReconnectingNotChangingConnections()
    {
        // Act
        _editingSession.Connect(_workplan.StepA, 0, _workplan.StepC, 0);

        //Assert
        Assert.That(HasLoseConnectors(_workplan), Is.False);
        Assert.That(_workplan.StepC.Inputs[0], Is.EqualTo(_workplan.StepA.Outputs[0]));
        Assert.That(_workplan.StepC.Inputs[0], Is.EqualTo(_workplan.StepB.Outputs[0]));

    }

    [Test]
    public void AutoLayoutPlacesConnectedStepsWithAnIncompleteJoin()
    {
        var workplan = new Workplan();
        var session = new WorkplanEditingSession(workplan);
        var start = WorkplanInstance.CreateConnector("Start", NodeClassification.Start);
        var end = WorkplanInstance.CreateConnector("End", NodeClassification.End);
        var failed = WorkplanInstance.CreateConnector("Failed", NodeClassification.Failed);
        var assembly = new DummyStep(2, "Assembly");
        var join = new JoinWorkplanStep(2);
        var disconnectedPosition = new Point(-200, -200);
        var disconnected = new DummyStep(1, "Disconnected") { Position = disconnectedPosition };
        workplan.Add(start, end, failed, assembly, join, disconnected);
        session.Connect(start, 0, assembly, 0);
        session.Connect(assembly, 0, join, 0);
        session.Connect(join, 0, end, 0);

        session.AutoLayout();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(assembly.Position.Y, Is.GreaterThan(start.Position.Y));
            Assert.That(join.Position.Y, Is.GreaterThan(assembly.Position.Y));
            Assert.That(end.Position.Y, Is.GreaterThan(join.Position.Y));
            Assert.That(disconnected.Position, Is.EqualTo(disconnectedPosition));
        }
    }

    [Test]
    public void EmptyPortsDoNotConnectSteps()
    {
        var workplan = new Workplan();
        var from = new DummyStep(2, "From");
        var disconnected = new JoinWorkplanStep(2);
        workplan.Add(from, disconnected);

        Assert.That(workplan.GetNextSteps(from), Is.Empty);
    }

    private static bool HasLoseConnectors(WorkplanDummy workplan)
    {
        foreach (var connector in workplan.Connectors)
        {
            if (connector.Classification != NodeClassification.Intermediate)
            {
                continue;
            }

            if (!workplan.Steps.Any(s => s.Outputs.Contains(connector)) && !workplan.Steps.Any(s => s.Inputs.Contains(connector)))
            {
                return true;
            }
        }
        return false;
    }
}
