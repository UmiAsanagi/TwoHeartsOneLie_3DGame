using System;
using UnityEngine;

namespace TwoHearts
{
    // Memilih hari semasa, mengaktifkan watak dan barang, serta mengira masa.
    [DefaultExecutionOrder(-100)]
    public class DayCycleManager : MonoBehaviour
    {
        public DaySetup[] days;
        public PartnerStealthAI[] partners;
        public Light mainLamp;
        [Tooltip("Bond daripada hari-hari yang berada dalam scene lain.")]
        public float bondFromOtherScenes;

        public DaySetup Day { get; private set; }
        public float RemainingTime { get; private set; }
        public float FullTime { get; private set; }
        public int StepIndex { get; private set; }
        public DayStep CurrentStep { get { return StepIndex < Day.steps.Length ? Day.steps[StepIndex] : null; } }
        public float StartingBond { get; private set; }
        // Benar apabila hari semasa dimainkan dalam scene lain (contoh: Hari 6 di kafe).
        public bool WrongScene { get; private set; }

        public event Action OnTimeOut;

        private void Awake()
        {
            int number = GameProgress.CurrentDay, part = GameProgress.Part;
            Day = Array.Find(days, d => d.dayNumber == number && d.part == part);
            WrongScene = Day == null;
            if (WrongScene) Day = days[0];
            StartingBond = bondFromOtherScenes + Day.bondBefore;
            foreach (DaySetup d in days)
            {
                d.gameObject.SetActive(d == Day);
                if (d.dayNumber < Day.dayNumber) StartingBond += d.bondReward;
            }

            FullTime = RemainingTime = Day.durationSeconds * GameSettings.TimeScale;
            RenderSettings.ambientLight = Day.ambient;
            mainLamp.color = Day.lamp;

            foreach (PartnerStealthAI p in partners)
            {
                PartnerPlan plan = Day.PlanFor(p.Id);
                p.gameObject.SetActive(plan != null);
                if (plan != null) p.Configure(plan);
            }
            RefreshSteps();
            Debug.Log("[Hari] Hari " + Day.dayNumber + (Day.part > 0 ? " (bahagian " + (Day.part + 1) + ")" : "") + " dimuatkan: " + Day.title);
        }

        public bool IsPresent(CharacterId id) { return Day.PlanFor(id) != null; }

        // Dipanggil oleh GameManager supaya masa berhenti semasa alibi, jeda dan tamat.
        public void Tick(float deltaTime)
        {
            if (RemainingTime <= 0f) return;
            RemainingTime = Mathf.Max(0f, RemainingTime - deltaTime);
            if (RemainingTime <= 0f && OnTimeOut != null) OnTimeOut();
        }

        // Pulangkan true jika semua langkah hari ini sudah siap.
        public bool AdvanceStep()
        {
            StepIndex++;
            RefreshSteps();
            return CurrentStep == null;
        }

        // Hanya barang dan tempat bagi langkah semasa boleh disentuh.
        private void RefreshSteps()
        {
            for (int i = 0; i < Day.steps.Length; i++)
            {
                Day.steps[i].item.GetComponent<Collider>().enabled = i == StepIndex;
                Day.steps[i].task.GetComponent<Collider>().enabled = i == StepIndex;
            }
        }
    }
}
