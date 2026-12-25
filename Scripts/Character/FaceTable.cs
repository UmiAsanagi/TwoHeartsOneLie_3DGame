namespace TwoHearts
{
    public enum Expression { Neutral, Smile, Happy, Tender, Blush, Shy, Curious, Smirk, Wary, Stare, Hollow, Angry, Shock, Sad, Pout }

    // Susunan mesti sama dengan petak dalam helaian tekstur muka.
    public enum EyeShape { Open, Half, Closed, Happy, Wide, Glare, Sad, Soft }
    public enum IrisShape { Normal, Stare, Spark, Hollow }
    public enum MouthShape { Smile, Neutral, Pout, Laugh, SmallA, BigA, O, E, Shout, Wavy, Smirk, Yandere, Gasp, Grit, Cat, Frown }

    // Satu ekspresi muka. Kening dan pandangan dalam milimeter, sudut dalam darjah.
    public struct Look
    {
        public EyeShape eye;
        public float browHeight, browAngle;
        public MouthShape mouth;
        public float blush, gloom;
        public IrisShape iris;
        public float irisScale, tear, gazeX, gazeY;

        public Look(EyeShape eye, float browHeight, float browAngle, MouthShape mouth, float blush, float gloom,
            IrisShape iris, float irisScale, float tear, float gazeX, float gazeY)
        {
            this.eye = eye;
            this.browHeight = browHeight;
            this.browAngle = browAngle;
            this.mouth = mouth;
            this.blush = blush;
            this.gloom = gloom;
            this.iris = iris;
            this.irisScale = irisScale;
            this.tear = tear;
            this.gazeX = gazeX;
            this.gazeY = gazeY;
        }
    }

    // Karuko lembut tetapi menakutkan apabila curiga. Ruka garang tetapi cepat malu.
    public static class FaceTable
    {
        public static Look Get(CharacterId id, Expression e) { return (id == CharacterId.Karuko ? Karuko : Ruka)[(int)e]; }

        private static readonly Look[] Karuko =
        {
            new Look(EyeShape.Open, 0f, -1f, MouthShape.Neutral, 0.25f, 0f, IrisShape.Normal, 1f, 0f, 0f, 0f), // Neutral
            new Look(EyeShape.Open, 0.8f, -3f, MouthShape.Smile, 0.4f, 0f, IrisShape.Normal, 1f, 0f, 0f, 0f), // Smile
            new Look(EyeShape.Happy, 3f, -6f, MouthShape.Laugh, 0.75f, 0f, IrisShape.Normal, 1f, 0f, 0f, 0f), // Happy
            new Look(EyeShape.Soft, 1.2f, -7f, MouthShape.Smile, 0.75f, 0f, IrisShape.Spark, 1.03f, 0f, 0f, 0f), // Tender
            new Look(EyeShape.Open, 3f, -10f, MouthShape.SmallA, 1f, 0f, IrisShape.Spark, 1.05f, 0f, 0f, 0f), // Blush
            new Look(EyeShape.Half, 2.2f, -13f, MouthShape.Wavy, 1f, 0f, IrisShape.Normal, 1f, 0f, 3.2f, -2.2f), // Shy
            new Look(EyeShape.Open, 4.5f, -2f, MouthShape.O, 0.3f, 0f, IrisShape.Normal, 0.97f, 0f, 0f, 0f), // Curious
            new Look(EyeShape.Soft, 0.6f, 1f, MouthShape.Smirk, 0.3f, 0f, IrisShape.Normal, 1f, 0f, 0f, 0f), // Smirk
            new Look(EyeShape.Glare, -2.2f, 7f, MouthShape.Neutral, 0.08f, 0.1f, IrisShape.Normal, 0.94f, 0f, 0f, 0f), // Wary
            new Look(EyeShape.Wide, 0.5f, -1f, MouthShape.Yandere, 0f, 0.8f, IrisShape.Stare, 0.86f, 0f, 0f, 0f), // Stare
            new Look(EyeShape.Soft, -1f, 2f, MouthShape.Yandere, 0f, 1f, IrisShape.Hollow, 0.95f, 0f, 0f, 0f), // Hollow
            new Look(EyeShape.Glare, -4.2f, 16f, MouthShape.Grit, 0.25f, 0.25f, IrisShape.Stare, 0.9f, 0f, 0f, 0f), // Angry
            new Look(EyeShape.Wide, 6f, -5f, MouthShape.Gasp, 0.1f, 0f, IrisShape.Normal, 0.66f, 0f, 0f, 0f), // Shock
            new Look(EyeShape.Sad, 1.5f, -19f, MouthShape.Frown, 0.35f, 0f, IrisShape.Spark, 1f, 1f, 0f, -1.2f), // Sad
            new Look(EyeShape.Half, -1f, 4f, MouthShape.Pout, 0.5f, 0f, IrisShape.Normal, 1f, 0f, -3f, 0f), // Pout
        };

        private static readonly Look[] Ruka =
        {
            new Look(EyeShape.Open, -1.8f, 11f, MouthShape.Pout, 0.45f, 0f, IrisShape.Normal, 1f, 0f, 0f, 0f), // Neutral
            new Look(EyeShape.Open, -0.6f, 7f, MouthShape.Smile, 0.5f, 0f, IrisShape.Normal, 1f, 0f, 0f, 0f), // Smile
            new Look(EyeShape.Happy, 2f, 4f, MouthShape.Laugh, 0.8f, 0f, IrisShape.Normal, 1f, 0f, 0f, 0f), // Happy
            new Look(EyeShape.Soft, 0.5f, -6f, MouthShape.Smile, 0.85f, 0f, IrisShape.Spark, 1.03f, 0f, 0f, 0f), // Tender
            new Look(EyeShape.Wide, 1.5f, 9f, MouthShape.Wavy, 1f, 0f, IrisShape.Normal, 0.86f, 0f, 0f, 0f), // Blush
            new Look(EyeShape.Half, -0.6f, 8f, MouthShape.Pout, 1f, 0f, IrisShape.Normal, 1f, 0f, 3.6f, -1.5f), // Shy
            new Look(EyeShape.Open, 4f, -1f, MouthShape.O, 0.4f, 0f, IrisShape.Normal, 0.97f, 0f, 0f, 0f), // Curious
            new Look(EyeShape.Open, -1f, 9f, MouthShape.Cat, 0.45f, 0f, IrisShape.Normal, 1f, 0f, 0f, 0f), // Smirk
            new Look(EyeShape.Glare, -3f, 14f, MouthShape.Pout, 0.3f, 0f, IrisShape.Normal, 0.96f, 0f, 0f, 0f), // Wary
            new Look(EyeShape.Wide, -3.6f, 20f, MouthShape.Grit, 0.6f, 0.12f, IrisShape.Stare, 0.84f, 0f, 0f, 0f), // Stare
            new Look(EyeShape.Soft, 1f, -10f, MouthShape.Frown, 0.1f, 0.5f, IrisShape.Hollow, 0.95f, 0f, 0f, -1.5f), // Hollow
            new Look(EyeShape.Glare, -3.6f, 25f, MouthShape.Shout, 0.75f, 0.18f, IrisShape.Normal, 0.9f, 0f, 0f, 0f), // Angry
            new Look(EyeShape.Wide, 6f, -3f, MouthShape.Gasp, 0.3f, 0f, IrisShape.Normal, 0.64f, 0f, 0f, 0f), // Shock
            new Look(EyeShape.Sad, 0.5f, -15f, MouthShape.Frown, 0.6f, 0f, IrisShape.Spark, 1f, 1f, 0f, -1.5f), // Sad
            new Look(EyeShape.Half, -2.2f, 13f, MouthShape.Pout, 0.8f, 0f, IrisShape.Normal, 1f, 0f, -3.6f, 0f), // Pout
        };
    }
}
