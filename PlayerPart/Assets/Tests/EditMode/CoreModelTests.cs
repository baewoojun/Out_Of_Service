using NUnit.Framework;
using OutOfService.Core;

namespace OutOfService.Tests
{
    /// <summary>
    /// Window > General > Test Runner > EditMode > Run All 로 실행.
    /// 플레이어 수치 로직(체력·스태미나·배터리·인벤토리·섭취시간)을 자동 검증한다.
    /// </summary>
    internal class FakeItem : IItemDefinition
    {
        private readonly string _id;
        private readonly int _max;
        public FakeItem(string id, int maxStack) { _id = id; _max = maxStack; }
        public string Id { get { return _id; } }
        public int MaxStack { get { return _max; } }
    }

    public class StaminaModelTests
    {
        private static StaminaModel Make()
        {
            // max 100, 초당 20 소모, 초당 10 회복, 1초 대기, 탈진 후 30 이상이면 다시 달리기
            return new StaminaModel(100f, 20f, 10f, 1f, 30f);
        }

        [Test]
        public void SprintingDrains()
        {
            var s = Make();
            Assert.IsTrue(s.Tick(1f, true));
            Assert.AreEqual(80f, s.Current, 0.001f);
        }

        [Test]
        public void RegenWaitsForDelay()
        {
            var s = Make();
            s.Tick(1f, true);          // 80
            s.Tick(0.5f, false);       // 대기 중 → 회복 없음
            Assert.AreEqual(80f, s.Current, 0.001f);
            s.Tick(0.5f, false);       // 누적 1초 → 이 프레임부터 회복
            Assert.Greater(s.Current, 80f);
        }

        [Test]
        public void ExhaustedBlocksSprintUntilThreshold()
        {
            var s = Make();
            s.Tick(5f, true);          // 0 → 탈진
            Assert.IsTrue(s.IsExhausted);
            Assert.IsFalse(s.Tick(0.1f, true), "탈진 중에는 달릴 수 없어야 함");

            for (int i = 0; i < 20; i++) s.Tick(0.1f, false); // 2초 쉼 → 대기 1초 + 회복 약 10
            Assert.IsTrue(s.IsExhausted, "30 미만이면 아직 탈진");

            for (int i = 0; i < 30; i++) s.Tick(0.1f, false); // +3초 → 약 40
            Assert.IsFalse(s.IsExhausted);
            Assert.IsTrue(s.Tick(0.1f, true));
        }

        [Test]
        public void JumpSpendsStamina()
        {
            var s = Make();
            Assert.IsTrue(s.TrySpend(12f));
            Assert.AreEqual(88f, s.Current, 0.001f);
        }

        [Test]
        public void JumpFailsWhenNotEnough()
        {
            var s = Make();
            s.Tick(4.7f, true);        // 6 남음
            Assert.IsFalse(s.TrySpend(12f), "모자라면 점프 불가");
            Assert.AreEqual(6f, s.Current, 0.001f, "실패하면 줄지 않음");
        }

        [Test]
        public void JumpBlockedWhileExhausted()
        {
            var s = Make();
            s.Tick(5f, true);          // 탈진
            s.Restore(20f);            // 20 (30 미만이라 아직 탈진)
            Assert.IsFalse(s.TrySpend(12f));
        }

        [Test]
        public void JumpResetsRegenDelay()
        {
            var s = Make();
            s.Tick(1f, true);          // 80
            s.Tick(0.9f, false);       // 대기 0.9초
            s.TrySpend(10f);           // 70, 대기 처음부터
            s.Tick(0.5f, false);       // 0.5초 → 아직 회복 없음
            Assert.AreEqual(70f, s.Current, 0.001f);
        }

        [Test]
        public void RestoreEndsExhaustion()
        {
            var s = Make();
            s.Tick(5f, true);
            Assert.IsTrue(s.IsExhausted);
            s.Restore(100f);           // 박카스
            Assert.IsFalse(s.IsExhausted);
            Assert.AreEqual(100f, s.Current, 0.001f);
        }

        [Test]
        public void NeverExceedsMax()
        {
            var s = Make();
            for (int i = 0; i < 100; i++) s.Tick(1f, false);
            Assert.AreEqual(100f, s.Current, 0.001f);
        }
    }

    public class BatteryModelTests
    {
        [Test]
        public void DrainsOnlyWhenOn()
        {
            var b = new BatteryModel(100f, 1f);
            b.Tick(10f);
            Assert.AreEqual(1f, b.Charge, 0.0001f);
            b.SetOn(true);
            b.Tick(10f);
            Assert.AreEqual(0.9f, b.Charge, 0.0001f);
        }

        [Test]
        public void AutoOffWhenEmpty()
        {
            var b = new BatteryModel(10f, 1f);
            b.SetOn(true);
            b.Tick(20f);
            Assert.IsTrue(b.IsEmpty);
            Assert.IsFalse(b.IsOn);
        }

        [Test]
        public void CannotTurnOnWhenEmpty()
        {
            var b = new BatteryModel(10f, 0f);
            Assert.IsFalse(b.Toggle());
        }

        [Test]
        public void RechargeClampsToFull()
        {
            var b = new BatteryModel(10f, 0.5f);
            b.Recharge(1f);
            Assert.AreEqual(1f, b.Charge, 0.0001f);
        }

        [Test]
        public void SetChargeZeroTurnsOff()
        {
            var b = new BatteryModel(10f, 1f);
            b.SetOn(true);
            b.SetCharge(0f);
            Assert.IsFalse(b.IsOn);
        }
    }

    public class InventoryModelTests
    {
        private FakeItem _milk;
        private FakeItem _key;
        private FakeItem _ramen;

        [SetUp]
        public void SetUp()
        {
            _milk = new FakeItem("banana_milk", 3);
            _key = new FakeItem("key_register", 3);
            _ramen = new FakeItem("cup_ramen", 1);
        }

        [Test]
        public void AddStacksIntoSameSlot()
        {
            var inv = new InventoryModel(4);
            inv.Add(_milk, 1);
            inv.Add(_milk, 1);
            Assert.AreEqual(2, inv.GetSlot(0).Count);
            Assert.IsTrue(inv.GetSlot(1).IsEmpty);
        }

        [Test]
        public void OverflowGoesToNextSlot()
        {
            var inv = new InventoryModel(4);
            Assert.AreEqual(0, inv.Add(_milk, 5));
            Assert.AreEqual(3, inv.GetSlot(0).Count);
            Assert.AreEqual(2, inv.GetSlot(1).Count);
            Assert.AreEqual(5, inv.Count("banana_milk"));
        }

        [Test]
        public void FullInventoryReturnsLeftover()
        {
            var inv = new InventoryModel(2);
            Assert.AreEqual(1, inv.Add(_ramen, 3));
            Assert.IsFalse(inv.CanAdd(_ramen, 1));
        }

        [Test]
        public void CanAddCountsPartialStacks()
        {
            var inv = new InventoryModel(1);
            inv.Add(_milk, 2);
            Assert.IsTrue(inv.CanAdd(_milk, 1));
            Assert.IsFalse(inv.CanAdd(_milk, 2));
            Assert.IsFalse(inv.CanAdd(_key, 1));
        }

        [Test]
        public void RemoveIsAtomic()
        {
            var inv = new InventoryModel(4);
            inv.Add(_key, 2);
            Assert.IsFalse(inv.Remove("key_register", 3), "모자라면 실패");
            Assert.AreEqual(2, inv.Count("key_register"), "실패 시 아무것도 빠지면 안 됨");
            Assert.IsTrue(inv.Remove("key_register", 2));
            Assert.AreEqual(0, inv.Count("key_register"));
            Assert.IsTrue(inv.GetSlot(0).IsEmpty);
        }

        [Test]
        public void RemoveAcrossMultipleSlots()
        {
            var inv = new InventoryModel(4);
            inv.Add(_milk, 5);           // [3][2]
            Assert.IsTrue(inv.Remove("banana_milk", 4));
            Assert.AreEqual(1, inv.Count("banana_milk"));
        }

        [Test]
        public void RemoveAtSpecificSlot()
        {
            var inv = new InventoryModel(4);
            inv.Add(_ramen, 1);
            inv.Add(_milk, 1);
            Assert.IsTrue(inv.RemoveAt(1, 1));
            Assert.IsTrue(inv.GetSlot(1).IsEmpty);
            Assert.IsFalse(inv.RemoveAt(1, 1));
            Assert.IsFalse(inv.RemoveAt(99, 1));
        }

        [Test]
        public void EmptiedSlotCanHoldDifferentItem()
        {
            var inv = new InventoryModel(1);
            inv.Add(_ramen, 1);
            inv.Remove("cup_ramen", 1);
            Assert.AreEqual(0, inv.Add(_key, 1));
            Assert.AreEqual("key_register", inv.GetSlot(0).Item.Id);
        }

        [Test]
        public void ChangedEventFires()
        {
            var inv = new InventoryModel(2);
            int changed = 0;
            inv.Changed += () => changed++;
            inv.Add(_milk, 1);
            inv.Remove("banana_milk", 1);
            inv.Remove("banana_milk", 1); // 실패 → 이벤트 없음
            Assert.AreEqual(2, changed);
        }
    }

    public class TimedActionModelTests
    {
        [Test]
        public void CompletesAfterDuration()
        {
            var a = new TimedActionModel();
            int done = 0;
            a.Completed += () => done++;
            a.Start(5f);                 // 컵라면 5초
            Assert.IsFalse(a.Tick(4.9f));
            Assert.IsTrue(a.Tick(0.2f));
            Assert.AreEqual(1, done);
            Assert.IsFalse(a.IsRunning);
        }

        [Test]
        public void CancelPreventsCompletion()
        {
            var a = new TimedActionModel();
            int done = 0, canceled = 0;
            a.Completed += () => done++;
            a.Canceled += () => canceled++;
            a.Start(5f);
            a.Tick(2f);
            a.Cancel();
            a.Tick(10f);
            Assert.AreEqual(0, done);
            Assert.AreEqual(1, canceled);
        }

        [Test]
        public void ZeroDurationCompletesImmediately()
        {
            var a = new TimedActionModel();
            int done = 0;
            a.Completed += () => done++;
            a.Start(0f);
            Assert.AreEqual(1, done);
        }

        [Test]
        public void ProgressGoesZeroToOne()
        {
            var a = new TimedActionModel();
            a.Start(4f);
            a.Tick(1f);
            Assert.AreEqual(0.25f, a.Progress, 0.0001f);
        }
    }
}
