using System;
using UnityEngine;

namespace TwoHearts
{
    // Satu langkah tugasan: ambil barang, kemudian letak di tempatnya.
    [Serializable]
    public class DayStep
    {
        public EvidenceObject item;
        public SneakyTask task;
        public string findObjective;
        public string placeObjective;
    }

    // Rancangan pergerakan seorang watak pada hari tersebut.
    [Serializable]
    public class PartnerPlan
    {
        public CharacterId id;
        public Waypoint start;
        public Waypoint[] stops;
        public bool randomOrder;
        public Waypoint discoverPoint;
        [TextArea] public string discoverLine;
    }

    // Semua tetapan untuk satu hari. Setiap hari ialah satu GameObject dalam scene.
    public class DaySetup : MonoBehaviour
    {
        public int dayNumber = 1;
        [Tooltip("Hari 5 mempunyai dua bahagian: 0 di sekolah, 1 di rumah. Hari lain sentiasa 0.")]
        public int part;
        [Tooltip("Bond daripada bahagian hari yang sama yang dimainkan dalam scene lain.")]
        public float bondBefore;
        public string title;
        [TextArea(3, 8)] public string intro;
        [TextArea(2, 6)] public string completeText;
        [Tooltip("Kata-kata gadis itu beberapa saat selepas hari bermula. Kosong jika tiada.")]
        public string openingLine = "";
        [Tooltip("Bunyi yang dimainkan apabila hari bermula, contohnya loceng sekolah.")]
        public string startSound = "";
        public float bondReward = 15f;
        public float durationSeconds = 180f;
        [Tooltip("Lebih tinggi bermakna syak naik lebih cepat.")]
        public float suspicionScale = 1f;
        public bool isFinale;
        public PartnerPlan[] plans;
        public DayStep[] steps;
        public AlibiQuestion[] questions;

        [Header("Suasana")]
        public Color ambient = new Color(0.66f, 0.6f, 0.6f);
        public Color lamp = new Color(1f, 0.82f, 0.64f);

        public PartnerPlan PlanFor(CharacterId id)
        {
            foreach (PartnerPlan p in plans) if (p.id == id) return p;
            return null;
        }
    }
}
