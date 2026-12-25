namespace TwoHearts
{
    // Satu baris dialog dengan lakonannya. {name} diganti dengan nama yang ditaip oleh pemain.
    public class DateLine
    {
        public readonly string text;
        public readonly Expression look;
        public readonly BodyPose pose;
        public readonly Emote emote;

        public DateLine(string text, Expression look, BodyPose pose = BodyPose.None, Emote emote = Emote.None)
        {
            this.text = text;
            this.look = look;
            this.pose = pose;
            this.emote = emote;
        }
    }

    // Pilihan pemain. hearts: berapa laju jantungnya. letter: ayat yang muncul dalam suratnya nanti.
    public class DateChoice
    {
        public readonly string[] options;
        public readonly int[] hearts;
        public readonly DateLine[] replies;
        public readonly string[] letter;

        public DateChoice(string[] options, int[] hearts, DateLine[] replies, string[] letter = null)
        {
            this.options = options;
            this.hearts = hearts;
            this.replies = replies;
            this.letter = letter;
        }
    }

    public class DateRoute
    {
        public CharacterId id;
        public string about, nickname, message, letterOpen, letterClose;
        public DateChoice meet, tonight, drink, charm, ask, shoulder, door, proposal;
        public DateLine[] arrive;
        public DateLine offerHand, warm, walkGlance, squeezeGood, squeezeBad, photoAsk, photoGood, photoOk, gate;
        public DateLine wheelIn, gazeStart, gazeWarm, gazeHot, gazeNag, gazeWin, askLine, stop, lean;
        public DateLine doorLine, kissAfter, propose, marry, goodnight;
        public Expression[] photoLooks;
        public BodyPose[] photoPoses;
        public string[] endings;
    }

    // Special Mode berlaku tujuh tahun selepas Story Mode. Karuko dan Ruka berumur 24 tahun.
    public static class DateScript
    {
        public static DateRoute Get(CharacterId id) { return id == CharacterId.Karuko ? Karuko : Ruka; }

        private static DateLine L(string text, Expression look, BodyPose pose = BodyPose.None, Emote emote = Emote.None) { return new DateLine(text, look, pose, emote); }

        private static readonly DateRoute Karuko = new DateRoute
        {
            id = CharacterId.Karuko,
            about = "24. Runs a small bookshop.\nStill remembers everything about you.",
            nickname = "Darling",
            message = "Are you home yet? I can see your light is on. Sleep well, {name}.",
            meet = new DateChoice(
                new[] { "Call her name.", "Cover her eyes.", "Stand beside her. Say nothing." }, new[] { 6, 10, 8 },
                new[]
                {
                    L("{name}. I knew it was you. I know the sound of your steps.", Expression.Tender, BodyPose.Clasp, Emote.Heart),
                    L("Warm hands... I would know them anywhere.", Expression.Blush, BodyPose.HandsFront, Emote.Heart),
                    L("You watched me for eleven seconds. I counted. I liked it.", Expression.Smirk, BodyPose.HairTuck)
                },
                new[] { "You called my name across the snow, and I pretended I had not been waiting for it all day.", "You covered my eyes, and for one second you were the whole world.", "You stood beside me and said nothing. Nobody else knows how to do that." }),
            arrive = new[]
            {
                L("You are seven minutes early. I have been here for forty.", Expression.Smile, BodyPose.HandsBack),
                L("Tonight you are only mine. Is that all right?", Expression.Tender, BodyPose.Cheek)
            },
            tonight = new DateChoice(
                new[] { "Tonight, and every night.", "Only if you are only mine.", "Do I get a choice?" }, new[] { 10, 8, 6 },
                new[]
                {
                    L("Say that again. Slowly.", Expression.Blush, BodyPose.Clasp, Emote.Heart),
                    L("I already am. I have been for seven years.", Expression.Tender, BodyPose.HairTuck, Emote.Heart),
                    L("No. ...But you came anyway.", Expression.Smirk, BodyPose.HandsBack)
                }),
            offerHand = L("It is slippery. Take my hand.", Expression.Smile, BodyPose.ReachLeft),
            warm = L("Your fingers are cold. Keep them here with mine.", Expression.Tender),
            walkGlance = L("If you keep looking at me like that, you will walk into a lamp post.", Expression.Blush),
            squeezeGood = L("You squeezed back. Every time. Do you know what that means?", Expression.Blush, BodyPose.None, Emote.Heart),
            squeezeBad = L("You missed one. I will forgive you. Once.", Expression.Smirk),
            drink = new DateChoice(
                new[] { "Strawberry hot chocolate", "Double hot chocolate", "Honey milk" }, new[] { 10, 4, 5 },
                new[]
                {
                    L("Strawberry. You remembered... after all these years.", Expression.Blush, BodyPose.Clasp, Emote.Sparkle),
                    L("This is not my favourite. But you chose it, so now it is.", Expression.Tender, BodyPose.Clasp),
                    L("This is not my favourite. But you chose it, so now it is.", Expression.Tender, BodyPose.Clasp)
                },
                new[] { "You still remember that I love strawberries.", "You bought me the wrong drink. I kept the cup anyway.", "You bought me the wrong drink. I kept the cup anyway." }),
            photoAsk = L("Take one picture of me. Look at it when you miss me.", Expression.Smile, BodyPose.HandsFront),
            photoGood = L("You caught me looking at you. I was not posing.", Expression.Blush, BodyPose.HairTuck, Emote.Heart),
            photoOk = L("Keep it. I will know if you delete it.", Expression.Smirk, BodyPose.HandsBack),
            charm = new DateChoice(
                new[] { "Two halves of one heart", "A little silver key", "A grumpy cat" }, new[] { 8, 10, 6 },
                new[]
                {
                    L("Half for you, half for me. They will never be far apart.", Expression.Tender, BodyPose.Clasp, Emote.Heart),
                    L("A key? Then you may open anything of mine. Even my phone.", Expression.Blush, BodyPose.Clasp, Emote.Heart),
                    L("A cat. Because I always follow you home?", Expression.Smirk, BodyPose.Cheek)
                },
                new[] { "Half of a heart is on my keys now. The other half had better be on yours.", "The little key is under my pillow. You may use it whenever you like.", "The cat sits on my shop counter and glares at everyone who is not you." }),
            gate = L("Come. I want you where nobody else can see you.", Expression.Smirk, BodyPose.Reach),
            wheelIn = L("Nobody can reach us up here. Just you, and me, and the lights.", Expression.Smile, BodyPose.SitLap),
            gazeStart = L("Look at me. Whoever looks away first, loses.", Expression.Smirk, BodyPose.SitCheek),
            gazeWarm = L("You have a little snow in your hair. I will not tell you where.", Expression.Tender, BodyPose.SitCheek),
            gazeHot = L("...You are not looking away.", Expression.Blush, BodyPose.SitLap, Emote.Dots),
            gazeNag = L("Eyes on me, darling.", Expression.Wary, BodyPose.SitCheek),
            gazeWin = L("...I lost. I have never looked away first before.", Expression.Shy, BodyPose.Fidget, Emote.Heart),
            askLine = L("Ask me anything. I will not lie to you tonight.", Expression.Tender, BodyPose.SitLap),
            ask = new DateChoice(
                new[] { "When did you fall for me?", "What scares you?", "What do you want most?" }, new[] { 9, 9, 10 },
                new[]
                {
                    L("The day you gave me your umbrella and went home in the rain.", Expression.Tender, BodyPose.SitCheek, Emote.Heart),
                    L("Waking up, and finding out that you were only a dream.", Expression.Sad, BodyPose.SitLap),
                    L("This. Exactly this. Every winter, until we are old.", Expression.Blush, BodyPose.SitLap, Emote.Heart)
                },
                new[] { "I still have your umbrella. I told you I lost it. I am sorry. I am not sorry.", "I pinched my hand on the wheel tonight. It hurt. So you are real.", "Every winter, until we are old. You nodded. I saw you nod." }),
            stop = L("It stopped. ...I asked them to stop it here.", Expression.Smirk, BodyPose.SitCheek, Emote.Sparkle),
            lean = L("Stay still. I want to hear your heart. ...It is so fast. Is that because of me?", Expression.Tender, BodyPose.SitLap, Emote.Heart),
            shoulder = new DateChoice(
                new[] { "It is always because of you.", "It is because we are high up.", "Rest your head on hers." }, new[] { 9, 6, 10 },
                new[]
                {
                    L("Good. Keep it that way.", Expression.Tender, BodyPose.SitLap, Emote.Heart),
                    L("Liar. You did not look at the view even once.", Expression.Smirk, BodyPose.SitLap),
                    L("...Oh. Now mine is fast too.", Expression.Blush, BodyPose.SitLap, Emote.Heart)
                }),
            doorLine = L("This is my door. I walked slowly on purpose. Did you notice?", Expression.Smile, BodyPose.HandsBack),
            door = new DateChoice(
                new[] { "I don't want to say goodnight.", "Close your eyes.", "Same time tomorrow?" }, new[] { 9, 10, 7 },
                new[]
                {
                    L("Then don't. Call me. I will stay awake until you fall asleep.", Expression.Blush, BodyPose.Clasp, Emote.Heart),
                    L("...All right. They are closed.", Expression.Tender, BodyPose.Clasp),
                    L("Tomorrow. And the day after. I already wrote it in your diary.", Expression.Smirk, BodyPose.Cheek)
                },
                new[] { "You did not want to say goodnight. So we will not. We will only say see you soon.", "I have not washed my forehead. I may never wash it again.", "I will see you tomorrow. I am already counting. 58,300 seconds." }),
            kissAfter = L("My forehead... That is not fair. I will not sleep tonight.", Expression.Blush, BodyPose.Fidget, Emote.Heart),
            propose = L("Wait. I was going to let you ask me first. I am tired of waiting.", Expression.Tender, BodyPose.Clasp),
            marry = L("Marry me, darling.", Expression.Tender, BodyPose.Clasp, Emote.Sparkle),
            proposal = new DateChoice(
                new[] { "Yes.", "I was going to ask you tomorrow." }, new[] { 10, 10 },
                new[]
                {
                    L("Then it is forever. You cannot take it back now.", Expression.Happy, BodyPose.Clasp, Emote.Heart),
                    L("I know. I found the ring in your left pocket. Yes. A thousand times, yes.", Expression.Happy, BodyPose.Clasp, Emote.Heart)
                }),
            goodnight = L("Goodnight. Dream of me. Only me.", Expression.Tender, BodyPose.Wave, Emote.Heart),
            photoLooks = new[] { Expression.Smile, Expression.Curious, Expression.Tender, Expression.Smirk, Expression.Happy, Expression.Neutral, Expression.Blush },
            photoPoses = new[] { BodyPose.HandsFront, BodyPose.Think, BodyPose.HairTuck, BodyPose.HandsBack, BodyPose.Clasp, BodyPose.HandsFront, BodyPose.Cheek },
            endings = new[] { "One more date", "Don't let go", "Forever, darling" },
            letterOpen = "My dearest {name},\n\nI am writing this before the snow on your coat has melted.",
            letterClose = "Sleep now. I will be the first thing you see in the morning.\n\nOnly yours,\nKaruko"
        };

        private static readonly DateRoute Ruka = new DateRoute
        {
            id = CharacterId.Ruka,
            about = "24. Coaches a swimming team.\nStill denies everything about you.",
            nickname = "Dummy",
            message = "home yet??? not that i care. ...text me back, {name}",
            meet = new DateChoice(
                new[] { "Call her name.", "Cover her eyes.", "Stand beside her. Say nothing." }, new[] { 7, 10, 7 },
                new[]
                {
                    L("You're late! ...Okay, you're not. I was early. Don't laugh!", Expression.Pout, BodyPose.BothHips, Emote.Sweat),
                    L("Hey! Who... oh. It's you. You can leave them there. Your hands are warm.", Expression.Blush, BodyPose.Fidget, Emote.Heart),
                    L("How long were you standing there?! Say something! Do I look weird?", Expression.Blush, BodyPose.Shock, Emote.Exclaim)
                },
                new[] { "You shouted my name in front of everyone. I looked cool about it. I did.", "You covered my eyes and I almost elbowed you. You're welcome.", "You just STOOD there staring at me. Do it again next time." }),
            arrive = new[]
            {
                L("This coat is new. I didn't buy it for tonight! ...I bought it for tonight.", Expression.Shy, BodyPose.HandsBack),
                L("So? Don't you have anything to say to me?", Expression.Pout, BodyPose.Crossed)
            },
            tonight = new DateChoice(
                new[] { "You are beautiful.", "The coat is nice. You are nicer.", "I forgot how to talk." }, new[] { 10, 8, 8 },
                new[]
                {
                    L("You can't just SAY that! ...Say it again later.", Expression.Blush, BodyPose.Fists, Emote.Heart),
                    L("That was so cheesy! I'll be thinking about it for a month.", Expression.Shy, BodyPose.Crossed, Emote.Sweat),
                    L("Heh. Good. Then I win.", Expression.Smirk, BodyPose.BothHips, Emote.Sparkle)
                }),
            offerHand = L("It's slippery, okay? That's the only reason. Give me your hand.", Expression.Shy, BodyPose.ReachLeft),
            warm = L("Your hand is so big. Don't let go! ...Because of the ice.", Expression.Blush),
            walkGlance = L("Eyes on the road! ...You can look a little.", Expression.Blush),
            squeezeGood = L("You squeezed back! Do you even know what that means?! ...Me too.", Expression.Blush, BodyPose.None, Emote.Heart),
            squeezeBad = L("You're so bad at this! Good thing you're cute.", Expression.Smirk),
            drink = new DateChoice(
                new[] { "Strawberry hot chocolate", "Double hot chocolate", "Honey milk" }, new[] { 4, 10, 5 },
                new[]
                {
                    L("This isn't double chocolate. Give me some of yours! We're sharing.", Expression.Pout, BodyPose.Clasp),
                    L("Double chocolate! You remembered! ...I mean, of course you did.", Expression.Happy, BodyPose.Clasp, Emote.Sparkle),
                    L("This isn't double chocolate. Give me some of yours! We're sharing.", Expression.Pout, BodyPose.Clasp)
                },
                new[] { "Wrong drink. You owe me a double chocolate. That means you have to see me again.", "You remembered the double chocolate. Do you know how unfair that is?", "Wrong drink. You owe me a double chocolate. That means you have to see me again." }),
            photoAsk = L("One picture. ONE! And make me look cute.", Expression.Shy, BodyPose.BothHips),
            photoGood = L("Hey, I wasn't ready! ...Do I always look that happy with you?", Expression.Blush, BodyPose.Fidget, Emote.Heart),
            photoOk = L("Show me! ...Fine. Keep it. But nobody else sees it!", Expression.Pout, BodyPose.Crossed),
            charm = new DateChoice(
                new[] { "Two halves of one heart", "A little silver key", "A grumpy cat" }, new[] { 10, 8, 7 },
                new[]
                {
                    L("Half each? That's so corny! ...Give me the left one.", Expression.Blush, BodyPose.Fidget, Emote.Heart),
                    L("A key? To what? ...Oh. Stop it, that's embarrassing!", Expression.Shy, BodyPose.Fists, Emote.Sweat),
                    L("It's angry and fluffy. ...Are you saying it looks like me?!", Expression.Angry, BodyPose.BothHips, Emote.Vein)
                },
                new[] { "I put the left half on my swimming whistle. The whole team saw. I don't care.", "I know what the key means. I'm not going to say it. You say it.", "I named the cat after you. It's grumpy too." }),
            gate = L("The ferris wheel? Just the two of us? I'm not nervous!", Expression.Blush, BodyPose.Fidget, Emote.Sweat),
            wheelIn = L("Wow, it's so pretty! Look! You can see our old school from here!", Expression.Happy, BodyPose.SitLap, Emote.Sparkle),
            gazeStart = L("What? Is there something on my face?", Expression.Curious, BodyPose.SitLap),
            gazeWarm = L("You're staring.", Expression.Shy, BodyPose.SitLap),
            gazeHot = L("Stop it! My face is burning!", Expression.Blush, BodyPose.Shock, Emote.Exclaim),
            gazeNag = L("...Why did you stop?", Expression.Pout, BodyPose.SitChin),
            gazeWin = L("Okay, fine! Look all you want. ...I'm looking too.", Expression.Tender, BodyPose.SitLap, Emote.Heart),
            askLine = L("Can I ask you something weird? Why me? I'm always angry, and I lie a lot.", Expression.Sad, BodyPose.SitLap),
            ask = new DateChoice(
                new[] { "You kicked my bag once. Then you fixed it.", "I like it when you shout.", "There was never anyone else." }, new[] { 9, 8, 10 },
                new[]
                {
                    L("You knew that was me?! It took me three hours to sew that!", Expression.Shock, BodyPose.Shock, Emote.Exclaim),
                    L("You're so weird! ...Don't ever change.", Expression.Blush, BodyPose.SitLap, Emote.Heart),
                    L("That's not fair... I'm not crying! I'm NOT!", Expression.Sad, BodyPose.Fidget, Emote.Heart)
                },
                new[] { "Three hours. I stabbed my thumb nine times. It was the best bag I ever sewed.", "You like it when I shout? Good. I'll shout at you when we're eighty.", "I didn't cry on the wheel. It was snow. Inside. Shut up." }),
            stop = L("It stopped?! It's not broken, right? ...Come here. Just until it moves.", Expression.Shock, BodyPose.SitLap, Emote.Exclaim),
            lean = L("If you tell anyone I did this, I'll be so mad. ...You smell nice.", Expression.Blush, BodyPose.SitLap, Emote.Heart),
            shoulder = new DateChoice(
                new[] { "It is our secret.", "I am telling everyone.", "Rest your head on hers." }, new[] { 9, 7, 10 },
                new[]
                {
                    L("Yeah. Just ours.", Expression.Tender, BodyPose.SitLap, Emote.Heart),
                    L("I'll push you out of here! ...After it starts moving.", Expression.Pout, BodyPose.SitLap, Emote.Vein),
                    L("Your head is heavy. ...Don't move it.", Expression.Tender, BodyPose.SitLap, Emote.Heart)
                }),
            doorLine = L("This is my place. You can go home now. ...Why are you really leaving?!", Expression.Pout, BodyPose.Fists, Emote.Vein),
            door = new DateChoice(
                new[] { "I don't want to say goodnight.", "Close your eyes.", "Same time tomorrow?" }, new[] { 9, 10, 7 },
                new[]
                {
                    L("Then don't say it, dummy! ...Call me. And don't hang up first.", Expression.Blush, BodyPose.Fists, Emote.Heart),
                    L("Why?! ...Fine. They're closed. Hurry up.", Expression.Shy, BodyPose.Clasp),
                    L("I'm busy tomorrow. ...What time?", Expression.Shy, BodyPose.Crossed, Emote.Heart)
                },
                new[] { "You said you didn't want to say goodnight. I replayed it eleven times.", "The FOREHEAD. I'm still mad. I'm still smiling. I'm mad that I'm smiling.", "Tomorrow. Don't be late. I'll be early, but don't you dare notice." }),
            kissAfter = L("My forehead? My FOREHEAD?! I wasn't expecting anything else! I wasn't!", Expression.Blush, BodyPose.Fists, Emote.Heart),
            propose = L("Hey, wait! I practiced this in the mirror, so don't laugh.", Expression.Blush, BodyPose.Fidget),
            marry = L("...Marry me.", Expression.Blush, BodyPose.Clasp, Emote.Sparkle),
            proposal = new DateChoice(
                new[] { "Yes.", "I was going to ask you tomorrow." }, new[] { 10, 10 },
                new[]
                {
                    L("Really? REALLY?! You can't take it back! ...I love you.", Expression.Happy, BodyPose.Cheer, Emote.Heart),
                    L("What?! I ruined it?! ...Ask me tomorrow anyway. I'll act surprised.", Expression.Blush, BodyPose.Shock, Emote.Heart)
                }),
            goodnight = L("Goodnight. ...Look back once when you go, okay? Just once.", Expression.Tender, BodyPose.WaveLeft, Emote.Heart),
            photoLooks = new[] { Expression.Pout, Expression.Smirk, Expression.Happy, Expression.Shy, Expression.Neutral, Expression.Tender, Expression.Blush },
            photoPoses = new[] { BodyPose.Crossed, BodyPose.BothHips, BodyPose.Cheer, BodyPose.HandsBack, BodyPose.HandHip, BodyPose.Clasp, BodyPose.Fidget },
            endings = new[] { "One more date", "Don't let go", "No take-backs" },
            letterOpen = "Dear {name},\n\nDon't read this in front of me. I mean it.",
            letterClose = "That's it. That's the letter. Go to sleep.\n\nYours (don't make it weird),\nRuka"
        };
    }
}
