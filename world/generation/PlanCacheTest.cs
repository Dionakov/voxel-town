using System.Collections.Generic;
using System;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public partial class PlanCacheTest
{
    public const int MaxPlans = 3;

    private readonly List<Vector2I> _builtPositions = [];

    [BeforeTest]
    public void BeforeTest()
    {
        _builtPositions.Clear();
    }

    [TestCase]
    public void BuildsAPlanOnce()
    {
        PlanCache<TestPlan> cache = new(MaxPlans, BuildPlan);
        PlanCacheTest.TestPlan plan = cache.GetPlan(new Vector2I(1, 2));
        AssertThat(plan.Position).IsEqual(new Vector2I(1, 2));
        AssertThat(cache.GetPlan(new Vector2I(1, 2))).IsSame(plan);
        AssertThat(_builtPositions).ContainsExactly(new Vector2I(1, 2));
    }

    [TestCase]
    public void KeepsAPlanPerPosition()
    {
        PlanCache<TestPlan> cache = new(MaxPlans, BuildPlan);
        GetPlans(cache, [0, 1, 2]);
        GetPlans(cache, [0, 1, 2]);
        AssertThat(_builtPositions).ContainsExactly(new Vector2I(0, 0), new Vector2I(1, 0), new Vector2I(2, 0));
    }

    [TestCase]
    public void ForgetsOnlyTheOldestPlanWhenFull()
    {
        PlanCache<TestPlan> cache = new(MaxPlans, BuildPlan);
        GetPlans(cache, [0, 1, 2, 3]);
        _builtPositions.Clear();
        GetPlans(cache, [1, 2, 3]);
        AssertThat(_builtPositions).IsEmpty();
        GetPlans(cache, [0]);
        AssertThat(_builtPositions).ContainsExactly(new Vector2I(0, 0));
    }

    /// <summary>
    /// Few plans for many positions, so the threads keep adding and removing plans under each other.
    /// Threads rather than the WorkerThreadPool, which may run them one after the other.
    /// </summary>
    [TestCase]
    public void ThreadsSharingACacheGetThePlanTheyAskedFor()
    {
        const int threadCount = 4;
        const int requestsPerThread = 5000;
        PlanCache<TestPlan> cache = new(MaxPlans, position => new(position));
        Func<int, int> countWrongPlans = step =>
        {
            int wrongCount = 0;
            for (int request = 0; request < requestsPerThread; request++)
            {
                Vector2I position = new Vector2I(request * step % (MaxPlans * 2), 0);
                PlanCacheTest.TestPlan plan = cache.GetPlan(position);
                if (plan == null || plan.Position != position)
                {
                    wrongCount += 1;
                }
            }
            return wrongCount;
        };
        List<System.Threading.Tasks.Task<int>> threads = [];
        for (int threadIndex = 0; threadIndex < threadCount; threadIndex++)
        {
            int step = threadIndex + 1;
            threads.Add(System.Threading.Tasks.Task.Factory.StartNew(() => countWrongPlans(step), System.Threading.Tasks.TaskCreationOptions.LongRunning));
        }
        foreach (System.Threading.Tasks.Task<int> thread in threads)
        {
            AssertThat(thread.Result).IsZero();
        }
    }

    private PlanCacheTest.TestPlan BuildPlan(Vector2I position)
    {
        _builtPositions.Add(position);
        return new TestPlan(position);
    }

    private void GetPlans(PlanCache<TestPlan> cache, List<int> columns)
    {
        foreach (int x in columns)
        {
            cache.GetPlan(new Vector2I(x, 0));
        }
    }

    public class TestPlan
    {
        public Vector2I Position { get; set; }

        public TestPlan(Vector2I planPosition)
        {
            Position = planPosition;
        }
    }
}
