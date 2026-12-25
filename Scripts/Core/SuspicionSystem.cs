using System;
using UnityEngine;

namespace TwoHearts
{
    public enum CharacterId { Karuko, Ruka }

    // Menyimpan nilai syak setiap watak dan nilai persahabatan (bond).
    public class SuspicionSystem : MonoBehaviour
    {
        [Header("Nilai Syak (0 - 100)")]
        [Range(0, 100)] public float karukoSuspicion;
        [Range(0, 100)] public float rukaSuspicion;

        [Header("Pengganda & Penurunan")]
        public float karukoGainMultiplier = 1.25f;
        public float rukaGainMultiplier = 1.0f;
        public float passiveDecayPerSec = 1.5f;
        public float karukoDecayMultiplier = 0.7f;

        [Header("Persahabatan")]
        [Range(0, 100)] public float bondProgress;

        public DayCycleManager dayCycle;

        public event Action<CharacterId, float> OnSuspicionChanged;
        public event Action<CharacterId> OnCaught;

        // Selagi alibi belum digunakan, syak dihadkan pada 99 supaya pemain sempat menjawab.
        private readonly bool[] _alibiAvailable = { true, true };

        public float Highest { get { return Mathf.Max(karukoSuspicion, rukaSuspicion); } }

        private void Start() { bondProgress = dayCycle.StartingBond; }

        public float Get(CharacterId id)
        {
            return id == CharacterId.Karuko ? karukoSuspicion : rukaSuspicion;
        }

        public bool IsAlibiAvailable(CharacterId id) { return _alibiAvailable[(int)id]; }
        public void UseAlibi(CharacterId id) { _alibiAvailable[(int)id] = false; }

        // Dipanggil oleh GameManager hanya semasa permainan berjalan.
        public void Tick(float deltaTime)
        {
            float loss = passiveDecayPerSec * GameSettings.DecayScale * deltaTime;
            Decay(CharacterId.Karuko, loss * karukoDecayMultiplier);
            Decay(CharacterId.Ruka, loss);
        }

        // Tambah syak dengan pengganda personaliti watak dan kesukaran hari.
        public void AddSuspicion(CharacterId id, float baseAmount)
        {
            float multiplier = id == CharacterId.Karuko ? karukoGainMultiplier : rukaGainMultiplier;
            float cap = IsAlibiAvailable(id) ? 99f : 100f;
            Set(id, Mathf.Min(Get(id) + baseAmount * multiplier * dayCycle.Day.suspicionScale * GameSettings.GainScale, cap));
        }

        // Ubah syak terus tanpa pengganda (digunakan oleh jawapan alibi).
        public void ApplyRawChange(CharacterId id, float amount) { Set(id, Get(id) + amount); }

        public void AddBond(float amount) { bondProgress = Mathf.Clamp(bondProgress + amount, 0f, 100f); }

        private void Decay(CharacterId id, float amount)
        {
            float current = Get(id);
            if (current > 0f) Set(id, current - amount);
        }

        private void Set(CharacterId id, float value)
        {
            value = Mathf.Clamp(value, 0f, 100f);
            if (id == CharacterId.Karuko) karukoSuspicion = value;
            else rukaSuspicion = value;

            if (OnSuspicionChanged != null) OnSuspicionChanged(id, value);
            if (value >= 100f && OnCaught != null) OnCaught(id);
        }
    }
}
