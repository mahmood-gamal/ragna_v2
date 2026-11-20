using System.Numerics;
using Game.Core.Ai;

namespace Game.Core.Tests.Ai;

public class MonsterBrainTests
{
    private static readonly Vector3 Spawn = new(10, 0, 10);

    private static MonsterBrain Brain(bool aggressive = false, float idle = 1f, params float[] rolls) =>
        new(new MonsterBehavior(aggressive, AggroRadius: 5f, LeashRadius: 12f, WanderRadius: 4f, IdleMin: idle, IdleMax: idle,
            ChaseRepathInterval: 0.3f), new FakeRandom(rolls));

    private static BrainInput In(Vector3 pos, Vector3? target = null, bool alive = true, bool moving = false,
        bool ready = true, float range = 1.2f, float dt = 0.1f) =>
        new(pos, Spawn, target, alive, moving, ready, range, dt);

    [Fact]
    public void Idle_WandersAfterTimerWithinRadius()
    {
        var brain = Brain(idle: 1f, rolls: [0f, 0.25f, 1f]); // idle roll, angle 90°, radius sqrt(1) = 4
        Assert.Equal(BrainCommand.None, brain.Tick(In(Spawn, dt: 0.5f)));

        var cmd = brain.Tick(In(Spawn, dt: 0.6f));

        Assert.Equal(BrainCommandType.MoveTo, cmd.Type);
        Assert.Equal(BrainState.Wander, brain.State);
        Assert.Equal(4f, Vector3.Distance(cmd.Point, Spawn), 3);
    }

    [Fact]
    public void Wander_ReturnsToIdleWhenArrived()
    {
        var brain = Brain(idle: 0f);
        brain.Tick(In(Spawn));
        Assert.Equal(BrainState.Wander, brain.State);
        brain.Tick(In(Spawn, moving: true));
        Assert.Equal(BrainState.Wander, brain.State);
        brain.Tick(In(Spawn, moving: false));
        Assert.Equal(BrainState.Idle, brain.State);
    }

    [Fact]
    public void Aggressive_ChasesTargetInsideAggroRadius()
    {
        var brain = Brain(aggressive: true, idle: 10f);
        var target = Spawn + new Vector3(4, 0, 0);

        var cmd = brain.Tick(In(Spawn, target));

        Assert.Equal(BrainState.Chase, brain.State);
        Assert.Equal(BrainCommand.MoveTo(target), cmd);
    }

    [Fact]
    public void Aggressive_IgnoresTargetOutsideAggroRadius()
    {
        var brain = Brain(aggressive: true, idle: 10f);
        brain.Tick(In(Spawn, Spawn + new Vector3(6, 0, 0)));
        Assert.Equal(BrainState.Idle, brain.State);
    }

    [Fact]
    public void Passive_IgnoresTargetUntilProvoked()
    {
        var brain = Brain(aggressive: false, idle: 10f);
        var target = Spawn + new Vector3(2, 0, 0);
        brain.Tick(In(Spawn, target));
        Assert.Equal(BrainState.Idle, brain.State);

        brain.Provoke();
        brain.Tick(In(Spawn, target));
        Assert.Equal(BrainState.Chase, brain.State);
    }

    [Fact]
    public void Chase_AttacksWhenInRange_ThenHoldsForCooldown()
    {
        var brain = Brain(aggressive: true, idle: 10f);
        var near = Spawn + new Vector3(1, 0, 0);
        brain.Tick(In(Spawn, Spawn + new Vector3(3, 0, 0)));

        Assert.Equal(BrainCommand.Attack, brain.Tick(In(Spawn, near)));
        Assert.Equal(BrainState.Attack, brain.State);
        Assert.Equal(BrainCommand.None, brain.Tick(In(Spawn, near, ready: false)));
        Assert.Equal(BrainCommand.Attack, brain.Tick(In(Spawn, near, ready: true)));
    }

    [Fact]
    public void Chase_RepathsOnInterval()
    {
        var brain = Brain(aggressive: true, idle: 10f);
        var target = Spawn + new Vector3(4, 0, 0);
        brain.Tick(In(Spawn, target));

        Assert.Equal(BrainCommand.None, brain.Tick(In(Spawn, target, moving: true, dt: 0.1f)));
        Assert.Equal(BrainCommandType.MoveTo, brain.Tick(In(Spawn, target, moving: true, dt: 0.25f)).Type);
    }

    [Fact]
    public void Attack_ResumesChaseWhenTargetSteppsAway()
    {
        var brain = Brain(aggressive: true, idle: 10f);
        brain.Tick(In(Spawn, Spawn + new Vector3(3, 0, 0)));
        brain.Tick(In(Spawn, Spawn + new Vector3(1, 0, 0)));
        Assert.Equal(BrainState.Attack, brain.State);

        var cmd = brain.Tick(In(Spawn, Spawn + new Vector3(2, 0, 0)));
        Assert.Equal(BrainState.Chase, brain.State);
        Assert.Equal(BrainCommandType.MoveTo, cmd.Type);
    }

    [Fact]
    public void Leash_ReturnsHomeAndRestoresHealth()
    {
        var brain = Brain(aggressive: true, idle: 10f);
        var far = Spawn + new Vector3(13, 0, 0);
        brain.Tick(In(Spawn, Spawn + new Vector3(4, 0, 0)));

        var cmd = brain.Tick(In(far, far + new Vector3(2, 0, 0)));
        Assert.Equal(BrainState.Return, brain.State);
        Assert.Equal(BrainCommand.MoveTo(Spawn), cmd);

        // Ignores the target while walking home
        Assert.Equal(BrainCommand.None, brain.Tick(In(Spawn + new Vector3(5, 0, 0), Spawn + new Vector3(5.5f, 0, 0), moving: true)));
        Assert.Equal(BrainState.Return, brain.State);

        var home = brain.Tick(In(Spawn + new Vector3(0.3f, 0, 0)));
        Assert.True(home.RestoreHealth);
        Assert.Equal(BrainState.Idle, brain.State);
    }

    [Fact]
    public void TargetDeath_ReturnsHome()
    {
        var brain = Brain(aggressive: true, idle: 10f);
        brain.Tick(In(Spawn, Spawn + new Vector3(3, 0, 0)));
        brain.Tick(In(Spawn + new Vector3(2, 0, 0), Spawn + new Vector3(3, 0, 0), alive: false));
        Assert.Equal(BrainState.Return, brain.State);
    }

    [Fact]
    public void Reset_ClearsProvocation()
    {
        var brain = Brain(idle: 10f);
        brain.Provoke();
        brain.Reset();
        brain.Tick(In(Spawn, Spawn + new Vector3(1, 0, 0)));
        Assert.Equal(BrainState.Idle, brain.State);
    }
}
