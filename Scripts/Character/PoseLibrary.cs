using System.Collections.Generic;
using UnityEngine;

namespace TwoHearts
{
    public enum BodyPose { None, HandsFront, HandsBack, Cheek, HairTuck, Crossed, HandHip, BothHips, Wave, Shock, Fists, Think, Stretch, Cheer, Clasp, Fidget, Reach, Stop, SitLap, SitTable, SitChin, SitCheek, WaveLeft, Lean, ReachLeft, HoldCup, SitTurn, Read, Drink, Water, Wash, Wipe, Sweep, Peek, Sill, Letter }
    public enum HandSpace { Free, Chest, Head, Hips }

    // Sasaran satu tangan dalam ruang watak (x kanan, y atas, z depan), diukur pada badan yang berdiri tegak.
    public struct Hand
    {
        public HandSpace space;
        public Vector3 wrist, elbow, fingers, palm;
        public float curl;

        public Hand(HandSpace space, Vector3 wrist, Vector3 elbow, Vector3 fingers, Vector3 palm, float curl)
        {
            this.space = space;
            this.wrist = wrist;
            this.elbow = elbow;
            this.fingers = fingers;
            this.palm = palm;
            this.curl = curl;
        }

        // Tangan bebas: tergantung dan berayun semasa berjalan.
        public static Hand Free { get { return new Hand(); } }
    }

    public class PoseData
    {
        public readonly Hand left, right;
        public readonly Vector3 spine, chest, head, hips;

        public PoseData(Hand left, Hand right, Vector3 spine, Vector3 chest, Vector3 head, Vector3 hips)
        {
            this.left = left;
            this.right = right;
            this.spine = spine;
            this.chest = chest;
            this.head = head;
            this.hips = hips;
        }
    }

    public static class PoseLibrary
    {
        public static PoseData Get(BodyPose pose) { return Poses[pose]; }

        private static readonly Dictionary<BodyPose, PoseData> Poses = new Dictionary<BodyPose, PoseData>
        {
            { BodyPose.None, new PoseData(Hand.Free, Hand.Free, Vector3.zero, Vector3.zero, Vector3.zero, Vector3.zero) },
            { BodyPose.HandsFront, new PoseData(
                new Hand(HandSpace.Hips, new Vector3(-0.05f, 0.8f, 0.168f), new Vector3(-0.75f, -0.2f, -0.35f), new Vector3(0.8f, -0.58f, 0.1f), new Vector3(-0.05f, -0.1f, -0.98f), 0.25f),
                new Hand(HandSpace.Hips, new Vector3(0.05f, 0.808f, 0.158f), new Vector3(0.75f, -0.2f, -0.35f), new Vector3(-0.8f, -0.58f, 0.1f), new Vector3(0.05f, -0.1f, -0.98f), 0.25f),
                new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f)) },
            { BodyPose.HandsBack, new PoseData(
                new Hand(HandSpace.Hips, new Vector3(-0.06f, 0.83f, -0.18f), new Vector3(-0.8f, 0.1f, -0.45f), new Vector3(0.75f, -0.62f, -0.1f), new Vector3(0f, 0f, -0.9f), 0.25f),
                new Hand(HandSpace.Hips, new Vector3(0.06f, 0.85f, -0.172f), new Vector3(0.8f, 0.1f, -0.45f), new Vector3(-0.75f, -0.62f, -0.1f), new Vector3(0f, 0f, -0.9f), 0.25f),
                new Vector3(0f, 0f, 0f), new Vector3(5f, 0f, 0f), new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f)) },
            { BodyPose.Cheek, new PoseData(
                new Hand(HandSpace.Chest, new Vector3(-0.02f, 1.045f, 0.178f), new Vector3(-0.9f, -0.3f, -0.1f), new Vector3(0.96f, 0.15f, 0.05f), new Vector3(0f, -0.2f, -0.95f), 0.35f),
                new Hand(HandSpace.Head, new Vector3(0.112f, 1.292f, 0.082f), new Vector3(0.62f, -1f, 0.1f), new Vector3(-0.1f, 1f, -0.02f), new Vector3(-0.8f, 0.1f, -0.55f), 0.22f),
                new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f), new Vector3(3f, -6f, -8f), new Vector3(0f, 0f, 0f)) },
            { BodyPose.HairTuck, new PoseData(
                Hand.Free,
                new Hand(HandSpace.Head, new Vector3(0.118f, 1.33f, 0.07f), new Vector3(0.55f, -1f, 0.35f), new Vector3(-0.1f, 0.9f, -0.42f), new Vector3(-0.85f, 0f, -0.25f), 0.45f),
                new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f), new Vector3(4f, 10f, 6f), new Vector3(0f, 0f, 0f)) },
            { BodyPose.Crossed, new PoseData(
                new Hand(HandSpace.Chest, new Vector3(0.06f, 1.05f, 0.19f), new Vector3(-0.85f, -0.6f, 0.15f), new Vector3(0.94f, 0.2f, -0.18f), new Vector3(0f, 0.4f, -0.85f), 0.3f),
                new Hand(HandSpace.Chest, new Vector3(-0.055f, 1.018f, 0.158f), new Vector3(0.85f, -0.6f, 0.15f), new Vector3(-0.94f, 0.1f, -0.2f), new Vector3(0f, 0.3f, -0.9f), 0.4f),
                new Vector3(0f, 0f, 0f), new Vector3(-4f, 0f, 0f), new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f)) },
            { BodyPose.HandHip, new PoseData(
                new Hand(HandSpace.Hips, new Vector3(-0.19f, 0.965f, 0.012f), new Vector3(-0.8f, 0.15f, -0.75f), new Vector3(0.45f, -0.62f, 0.62f), new Vector3(0.75f, 0.5f, -0.25f), 0.3f),
                Hand.Free,
                new Vector3(0f, 0f, -2f), new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f), new Vector3(-0.018f, -0.004f, 0f)) },
            { BodyPose.BothHips, new PoseData(
                new Hand(HandSpace.Hips, new Vector3(-0.19f, 0.965f, 0.012f), new Vector3(-0.8f, 0.15f, -0.75f), new Vector3(0.45f, -0.62f, 0.62f), new Vector3(0.75f, 0.5f, -0.25f), 0.3f),
                new Hand(HandSpace.Hips, new Vector3(0.19f, 0.965f, 0.012f), new Vector3(0.8f, 0.15f, -0.75f), new Vector3(-0.45f, -0.62f, 0.62f), new Vector3(-0.75f, 0.5f, -0.25f), 0.3f),
                new Vector3(0f, 0f, 0f), new Vector3(-3f, 0f, 0f), new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f)) },
            { BodyPose.Wave, new PoseData(
                Hand.Free,
                new Hand(HandSpace.Chest, new Vector3(0.27f, 1.345f, 0.14f), new Vector3(0.35f, -1f, -0.1f), new Vector3(0.1f, 1f, 0.1f), new Vector3(0f, 0f, 1f), 0.05f),
                new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f), new Vector3(0f, 4f, 5f), new Vector3(0f, 0f, 0f)) },
            { BodyPose.Shock, new PoseData(
                new Hand(HandSpace.Chest, new Vector3(-0.12f, 1.2f, 0.215f), new Vector3(-0.65f, -0.9f, -0.05f), new Vector3(0.25f, 1f, -0.1f), new Vector3(0.2f, 0f, -0.98f), 0.25f),
                new Hand(HandSpace.Chest, new Vector3(0.12f, 1.2f, 0.215f), new Vector3(0.65f, -0.9f, -0.05f), new Vector3(-0.25f, 1f, -0.1f), new Vector3(-0.2f, 0f, -0.98f), 0.25f),
                new Vector3(0f, 0f, 0f), new Vector3(-9f, 0f, 0f), new Vector3(-3f, 0f, 0f), new Vector3(0f, 0f, 0f)) },
            { BodyPose.Fists, new PoseData(
                new Hand(HandSpace.Hips, new Vector3(-0.25f, 0.835f, -0.03f), new Vector3(-0.45f, 0.1f, -0.85f), new Vector3(-0.14f, -0.98f, 0.12f), new Vector3(0.95f, -0.15f, -0.05f), 1f),
                new Hand(HandSpace.Hips, new Vector3(0.25f, 0.835f, -0.03f), new Vector3(0.45f, 0.1f, -0.85f), new Vector3(0.14f, -0.98f, 0.12f), new Vector3(-0.95f, -0.15f, -0.05f), 1f),
                new Vector3(0f, 0f, 0f), new Vector3(7f, 0f, 0f), new Vector3(-6f, 0f, 0f), new Vector3(0f, 0f, 0f)) },
            { BodyPose.Think, new PoseData(
                new Hand(HandSpace.Chest, new Vector3(0.045f, 1.05f, 0.18f), new Vector3(-0.9f, -0.4f, -0.1f), new Vector3(0.95f, 0.15f, 0.05f), new Vector3(0f, -0.2f, -0.95f), 0.35f),
                new Hand(HandSpace.Head, new Vector3(0.02f, 1.268f, 0.178f), new Vector3(0.55f, -1f, 0.1f), new Vector3(-0.3f, 0.93f, -0.22f), new Vector3(-0.15f, -0.1f, -0.95f), 0.7f),
                new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f), new Vector3(6f, -8f, -4f), new Vector3(0f, 0f, 0f)) },
            { BodyPose.Stretch, new PoseData(
                new Hand(HandSpace.Chest, new Vector3(-0.09f, 1.64f, -0.02f), new Vector3(-0.95f, 0.35f, 0f), new Vector3(0.62f, 0.78f, 0f), new Vector3(0f, 1f, 0f), 0.2f),
                new Hand(HandSpace.Chest, new Vector3(0.07f, 1.65f, -0.03f), new Vector3(0.95f, 0.35f, 0f), new Vector3(-0.62f, 0.78f, 0f), new Vector3(0f, 1f, 0f), 0.2f),
                new Vector3(-3f, 0f, 0f), new Vector3(-8f, 0f, 0f), new Vector3(-8f, 0f, 0f), new Vector3(0f, 0f, 0f)) },
            { BodyPose.Cheer, new PoseData(
                new Hand(HandSpace.Chest, new Vector3(-0.2f, 1.44f, 0.12f), new Vector3(-0.75f, -0.7f, -0.15f), new Vector3(0.05f, 1f, 0f), new Vector3(0.25f, 0f, 0.95f), 1f),
                new Hand(HandSpace.Chest, new Vector3(0.2f, 1.44f, 0.12f), new Vector3(0.75f, -0.7f, -0.15f), new Vector3(-0.05f, 1f, 0f), new Vector3(-0.25f, 0f, 0.95f), 1f),
                new Vector3(0f, 0f, 0f), new Vector3(-4f, 0f, 0f), new Vector3(-4f, 0f, 0f), new Vector3(0f, 0f, 0f)) },
            { BodyPose.Clasp, new PoseData(
                new Hand(HandSpace.Chest, new Vector3(-0.038f, 1.12f, 0.225f), new Vector3(-0.8f, -0.65f, 0f), new Vector3(0.1f, 0.88f, 0.45f), new Vector3(0.98f, -0.1f, 0f), 0.08f),
                new Hand(HandSpace.Chest, new Vector3(0.038f, 1.12f, 0.225f), new Vector3(0.8f, -0.65f, 0f), new Vector3(-0.1f, 0.88f, 0.45f), new Vector3(-0.98f, -0.1f, 0f), 0.08f),
                new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f), new Vector3(2f, 0f, -5f), new Vector3(0f, 0f, 0f)) },
            { BodyPose.Fidget, new PoseData(
                new Hand(HandSpace.Chest, new Vector3(-0.06f, 1.085f, 0.215f), new Vector3(-0.8f, -0.6f, -0.05f), new Vector3(0.72f, 0.42f, 0.45f), new Vector3(0.2f, -0.75f, -0.6f), 0.55f),
                new Hand(HandSpace.Chest, new Vector3(0.06f, 1.085f, 0.215f), new Vector3(0.8f, -0.6f, -0.05f), new Vector3(-0.72f, 0.42f, 0.45f), new Vector3(-0.2f, -0.75f, -0.6f), 0.55f),
                new Vector3(0f, 0f, 0f), new Vector3(5f, 0f, 0f), new Vector3(9f, 0f, 4f), new Vector3(0f, 0f, 0f)) },
            { BodyPose.Reach, new PoseData(
                Hand.Free,
                new Hand(HandSpace.Chest, new Vector3(0.145f, 1.13f, 0.39f), new Vector3(0.4f, -1f, -0.2f), new Vector3(-0.05f, -0.2f, 0.96f), new Vector3(-0.7f, -0.7f, 0.05f), 0.35f),
                new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f)) },
            { BodyPose.Stop, new PoseData(
                Hand.Free,
                new Hand(HandSpace.Chest, new Vector3(0.13f, 1.23f, 0.36f), new Vector3(0.45f, -1f, -0.2f), new Vector3(0f, 0.98f, 0.18f), new Vector3(0f, -0.15f, 1f), 0f),
                new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f)) },
            { BodyPose.SitLap, new PoseData(
                new Hand(HandSpace.Hips, new Vector3(-0.058f, 0.905f, 0.215f), new Vector3(-0.8f, -0.1f, -0.45f), new Vector3(0.62f, -0.45f, 0.62f), new Vector3(0f, -0.98f, -0.15f), 0.25f),
                new Hand(HandSpace.Hips, new Vector3(0.058f, 0.912f, 0.205f), new Vector3(0.8f, -0.1f, -0.45f), new Vector3(-0.62f, -0.45f, 0.62f), new Vector3(0f, -0.98f, -0.15f), 0.25f),
                new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f)) },
            { BodyPose.SitTable, new PoseData(
                new Hand(HandSpace.Hips, new Vector3(-0.12f, 1.095f, 0.3f), new Vector3(-0.85f, -0.35f, -0.25f), new Vector3(0.75f, -0.05f, 0.6f), new Vector3(0f, -1f, 0f), 0.2f),
                new Hand(HandSpace.Hips, new Vector3(0.12f, 1.1f, 0.29f), new Vector3(0.85f, -0.35f, -0.25f), new Vector3(-0.75f, -0.05f, 0.6f), new Vector3(0f, -1f, 0f), 0.2f),
                new Vector3(0f, 0f, 0f), new Vector3(4f, 0f, 0f), new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f)) },
            { BodyPose.SitChin, new PoseData(
                new Hand(HandSpace.Head, new Vector3(-0.052f, 1.262f, 0.172f), new Vector3(-0.42f, -1f, 0.45f), new Vector3(0.12f, 0.95f, -0.3f), new Vector3(0.3f, 0.1f, -0.9f), 0.55f),
                new Hand(HandSpace.Head, new Vector3(0.052f, 1.262f, 0.172f), new Vector3(0.42f, -1f, 0.45f), new Vector3(-0.12f, 0.95f, -0.3f), new Vector3(-0.3f, 0.1f, -0.9f), 0.55f),
                new Vector3(9f, 0f, 0f), new Vector3(8f, 0f, 0f), new Vector3(-12f, 0f, 0f), new Vector3(0f, 0f, 0f)) },
            { BodyPose.SitCheek, new PoseData(
                new Hand(HandSpace.Hips, new Vector3(-0.09f, 1.098f, 0.3f), new Vector3(-0.85f, -0.35f, -0.25f), new Vector3(0.85f, -0.05f, 0.45f), new Vector3(0f, -1f, 0f), 0.2f),
                new Hand(HandSpace.Head, new Vector3(0.11f, 1.288f, 0.095f), new Vector3(0.62f, -1f, 0.25f), new Vector3(-0.1f, 1f, -0.06f), new Vector3(-0.8f, 0.1f, -0.55f), 0.35f),
                new Vector3(6f, 0f, 2f), new Vector3(6f, 0f, 0f), new Vector3(-8f, 4f, -9f), new Vector3(0f, 0f, 0f)) },
            // Lambaian tangan kiri, supaya tidak menutup gadis di sebelah kanannya.
            { BodyPose.WaveLeft, new PoseData(
                new Hand(HandSpace.Chest, new Vector3(-0.27f, 1.345f, 0.14f), new Vector3(-0.35f, -1f, -0.1f), new Vector3(-0.1f, 1f, 0.1f), new Vector3(0f, 0f, 1f), 0.05f),
                Hand.Free,
                new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f), new Vector3(0f, -4f, -5f), new Vector3(0f, 0f, 0f)) },
            { BodyPose.ReachLeft, new PoseData(
                new Hand(HandSpace.Chest, new Vector3(-0.145f, 1.13f, 0.39f), new Vector3(-0.4f, -1f, -0.2f), new Vector3(0.05f, -0.2f, 0.96f), new Vector3(0.7f, -0.7f, 0.05f), 0.35f),
                Hand.Free,
                new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f)) },
            // Dua tangan memegang cawan di hadapan dada.
            { BodyPose.HoldCup, new PoseData(
                new Hand(HandSpace.Chest, new Vector3(-0.088f, 1.135f, 0.225f), new Vector3(-0.8f, -0.75f, 0f), new Vector3(0.42f, 0.30f, 0.86f), new Vector3(0.88f, -0.05f, -0.45f), 0.42f),
                new Hand(HandSpace.Chest, new Vector3(0.088f, 1.135f, 0.225f), new Vector3(0.8f, -0.75f, 0f), new Vector3(-0.42f, 0.30f, 0.86f), new Vector3(-0.88f, -0.05f, -0.45f), 0.42f),
                new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f), new Vector3(3f, 0f, -4f), new Vector3(0f, 0f, 0f)) },
            // ---------- Aktiviti harian. Barangnya ditunjukkan oleh ActivityProps. ----------
            { BodyPose.Read, new PoseData(
                new Hand(HandSpace.Chest, new Vector3(-0.118f, 1.062f, 0.222f), new Vector3(-0.85f, -0.75f, -0.05f), new Vector3(0.42f, 0.24f, 0.86f), new Vector3(0.30f, 0.82f, -0.48f), 0.30f),
                new Hand(HandSpace.Chest, new Vector3(0.118f, 1.062f, 0.222f), new Vector3(0.85f, -0.75f, -0.05f), new Vector3(-0.42f, 0.24f, 0.86f), new Vector3(-0.30f, 0.82f, -0.48f), 0.30f),
                new Vector3(0f, 0f, 0f), new Vector3(3f, 0f, 0f), new Vector3(15f, 0f, 0f), new Vector3(0f, 0f, 0f)) },
            // Seperti Read, tetapi tangan lebih rapat untuk kad, nota dan penanda buku.
            { BodyPose.Letter, new PoseData(
                new Hand(HandSpace.Chest, new Vector3(-0.090f, 1.092f, 0.205f), new Vector3(-0.85f, -0.75f, -0.05f), new Vector3(0.42f, 0.30f, 0.84f), new Vector3(0.30f, 0.80f, -0.52f), 0.36f),
                new Hand(HandSpace.Chest, new Vector3(0.090f, 1.092f, 0.205f), new Vector3(0.85f, -0.75f, -0.05f), new Vector3(-0.42f, 0.30f, 0.84f), new Vector3(-0.30f, 0.80f, -0.52f), 0.36f),
                new Vector3(0f, 0f, 0f), new Vector3(2f, 0f, 0f), new Vector3(9f, 0f, 0f), new Vector3(0f, 0f, 0f)) },
            { BodyPose.Drink, new PoseData(
                Hand.Free,
                new Hand(HandSpace.Chest, new Vector3(0.145f, 1.115f, 0.215f), new Vector3(0.75f, -0.85f, -0.05f), new Vector3(-0.42f, 0.18f, 0.88f), new Vector3(-0.90f, 0.02f, -0.42f), 0.62f),
                new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f), new Vector3(2f, -4f, 0f), new Vector3(0f, 0f, 0f)) },
            { BodyPose.Water, new PoseData(
                Hand.Free,
                new Hand(HandSpace.Chest, new Vector3(0.155f, 1.075f, 0.315f), new Vector3(0.55f, -0.75f, -0.45f), new Vector3(-0.05f, -0.30f, 0.95f), new Vector3(-0.12f, -0.94f, -0.30f), 0.85f),
                new Vector3(5f, 0f, 0f), new Vector3(5f, -6f, 0f), new Vector3(14f, 4f, 0f), new Vector3(0f, 0f, 0f)) },
            { BodyPose.Wash, new PoseData(
                new Hand(HandSpace.Chest, new Vector3(-0.098f, 1.055f, 0.355f), new Vector3(-0.75f, -0.80f, -0.20f), new Vector3(0.48f, 0.02f, 0.87f), new Vector3(0.10f, 0.95f, -0.20f), 0.25f),
                new Hand(HandSpace.Chest, new Vector3(0.080f, 1.110f, 0.340f), new Vector3(0.80f, -0.70f, -0.20f), new Vector3(-0.42f, -0.22f, 0.88f), new Vector3(-0.10f, -0.95f, -0.15f), 0.18f),
                new Vector3(4f, 0f, 0f), new Vector3(6f, 0f, 0f), new Vector3(15f, 0f, 0f), new Vector3(0f, 0f, 0f)) },
            { BodyPose.Wipe, new PoseData(
                new Hand(HandSpace.Hips, new Vector3(-0.19f, 0.965f, 0.012f), new Vector3(-0.8f, 0.15f, -0.75f), new Vector3(0.45f, -0.62f, 0.62f), new Vector3(0.75f, 0.5f, -0.25f), 0.3f),
                new Hand(HandSpace.Chest, new Vector3(0.115f, 1.375f, 0.335f), new Vector3(0.65f, -0.90f, -0.10f), new Vector3(-0.10f, 0.96f, 0.10f), new Vector3(0f, -0.10f, 0.99f), 0.10f),
                new Vector3(0f, 0f, 0f), new Vector3(-3f, 0f, 0f), new Vector3(-8f, 0f, 0f), new Vector3(0f, 0f, 0f)) },
            { BodyPose.Sweep, new PoseData(
                new Hand(HandSpace.Chest, new Vector3(-0.055f, 0.955f, 0.270f), new Vector3(-0.85f, -0.45f, -0.35f), new Vector3(0.72f, -0.10f, 0.68f), new Vector3(0.45f, 0.55f, -0.70f), 0.85f),
                new Hand(HandSpace.Chest, new Vector3(0.105f, 1.150f, 0.205f), new Vector3(0.85f, -0.60f, -0.20f), new Vector3(-0.62f, 0.20f, 0.75f), new Vector3(-0.55f, -0.30f, -0.78f), 0.85f),
                new Vector3(6f, 0f, 0f), new Vector3(6f, 0f, 0f), new Vector3(13f, 0f, 0f), new Vector3(0f, 0f, 0f)) },
            { BodyPose.Peek, new PoseData(
                new Hand(HandSpace.Hips, new Vector3(-0.150f, 0.870f, 0.150f), new Vector3(-0.8f, 0.1f, -0.6f), new Vector3(0.35f, -0.85f, 0.35f), new Vector3(0.3f, 0.2f, -0.9f), 0.25f),
                new Hand(HandSpace.Chest, new Vector3(0.115f, 0.925f, 0.375f), new Vector3(0.6f, -0.6f, -0.5f), new Vector3(-0.12f, -0.62f, 0.78f), new Vector3(-0.55f, -0.62f, -0.55f), 0.45f),
                new Vector3(15f, 0f, 0f), new Vector3(10f, 0f, 0f), new Vector3(10f, 0f, 0f), new Vector3(0f, 0f, 0f)) },
            { BodyPose.Sill, new PoseData(
                new Hand(HandSpace.Chest, new Vector3(-0.185f, 0.985f, 0.290f), new Vector3(-0.75f, -0.45f, -0.55f), new Vector3(0.28f, -0.10f, 0.95f), new Vector3(0f, -0.98f, -0.12f), 0.12f),
                new Hand(HandSpace.Chest, new Vector3(0.185f, 0.985f, 0.290f), new Vector3(0.75f, -0.45f, -0.55f), new Vector3(-0.28f, -0.10f, 0.95f), new Vector3(0f, -0.98f, -0.12f), 0.12f),
                new Vector3(5f, 0f, 0f), new Vector3(3f, 0f, 0f), new Vector3(-6f, 0f, 3f), new Vector3(0f, 0f, 0f)) },
            // Duduk di sebelah kanan pemain dan memusingkan badan ke arahnya.
            { BodyPose.SitTurn, new PoseData(
                new Hand(HandSpace.Hips, new Vector3(-0.058f, 0.905f, 0.215f), new Vector3(-0.8f, -0.1f, -0.45f), new Vector3(0.62f, -0.45f, 0.62f), new Vector3(0f, -0.98f, -0.15f), 0.25f),
                new Hand(HandSpace.Hips, new Vector3(0.058f, 0.912f, 0.205f), new Vector3(0.8f, -0.1f, -0.45f), new Vector3(-0.62f, -0.45f, 0.62f), new Vector3(0f, -0.98f, -0.15f), 0.25f),
                new Vector3(0f, -18f, 3f), new Vector3(0f, -20f, 3f), new Vector3(0f, 0f, 5f), new Vector3(0f, 0f, 0f)) },
            // Duduk bersandar pada bahu orang di sebelah kirinya.
            { BodyPose.Lean, new PoseData(
                new Hand(HandSpace.Hips, new Vector3(-0.058f, 0.905f, 0.215f), new Vector3(-0.8f, -0.1f, -0.45f), new Vector3(0.62f, -0.45f, 0.62f), new Vector3(0f, -0.98f, -0.15f), 0.25f),
                new Hand(HandSpace.Hips, new Vector3(0.058f, 0.912f, 0.205f), new Vector3(0.8f, -0.1f, -0.45f), new Vector3(-0.62f, -0.45f, 0.62f), new Vector3(0f, -0.98f, -0.15f), 0.25f),
                new Vector3(0f, 0f, 9f), new Vector3(0f, 0f, 8f), new Vector3(6f, -8f, 16f), new Vector3(0f, 0f, 0f)) },
        };
    }
}
