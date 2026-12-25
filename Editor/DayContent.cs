using K = TwoHearts.AlibiChoice;

namespace TwoHearts.EditorTools
{
    // Semua dialog alibi. Susunan setiap soalan: jawapan baik, jawapan lemah, jawapan yang membocorkan rahsia.
    public static class DayContent
    {
        private const CharacterId Karuko = CharacterId.Karuko;
        private const CharacterId Ruka = CharacterId.Ruka;

        private static AlibiQuestion Q(CharacterId who, AlibiContext context, string line,
            string good, string goodReply, string weak, string weakReply, string bad, string badReply)
        {
            return new AlibiQuestion(who, context, line,
                new K(good, who == Karuko ? -18f : -15f, goodReply),
                new K(weak, who == Karuko ? 10f : 12f, weakReply),
                new K(bad, 100f, badReply));
        }

        private static AlibiQuestion Final(CharacterId who, string line,
            string good, string goodReply, string weak, string weakReply, string bad, string badReply)
        {
            return new AlibiQuestion(who, AlibiContext.Other, line,
                new K(good, -8f, goodReply), new K(weak, 25f, weakReply), new K(bad, 100f, badReply));
        }

        public static AlibiQuestion[] ForDay(int day, int part = 0)
        {
            // Separuh pertama Hari 5 berlaku di sekolah bersama Ruka.
            if (day == 5 && part == 0) return School();
            switch (day)
            {
                case 1: return new[]
                {
                    Q(Karuko, AlibiContext.Placing, "Why are you standing so close to that table? Is there something you don't want me to know... darling?",
                        "I was just tidying up so you'd be comfortable.", "...You did that for me? You're so sweet.",
                        "It's nothing, you're imagining things.", "Imagining things. Right.",
                        "That's the bookmark Ruka left behind.", "...Ruka?"),
                    Q(Karuko, AlibiContext.Carrying, "What's that in your hand? You've been holding it so carefully.",
                        "Just something for the book I'm reading.", "Then read to me later, okay?",
                        "Why do you always have to check on me?", "Because I care. Shouldn't I?",
                        "Ruka lent it to me.", "...Ruka?")
                };
                case 2: return new[]
                {
                    Q(Ruka, AlibiContext.Placing, "H-Hey! What are you doing to the radio?! Don't tell me you're thinking about that woman!",
                        "A new song went viral, I just wanted to try it.", "Oh. Well... it better be good.",
                        "You get jealous way too easily.", "I am NOT jealous!",
                        "Karuko likes this song, so I put it on.", "So it IS about her."),
                    Q(Ruka, AlibiContext.Carrying, "Is that a cassette? Who even uses those anymore?",
                        "I found it at a thrift shop. I like old things.", "Heh. You're such an old man.",
                        "Does it matter?", "It does when you say it like that!",
                        "Karuko made it.", "She made you a MIXTAPE?!")
                };
                case 3: return new[]
                {
                    Q(Karuko, AlibiContext.Placing, "Darling... why is your hand in my bag?",
                        "Your key charm was falling off. I fixed it.", "You noticed my charm? You really do look at me.",
                        "I wasn't touching it.", "I saw you, though.",
                        "I'm leaving you a note about Ruka.", "About... Ruka."),
                    Q(Karuko, AlibiContext.Carrying, "You wrote a letter? Who is it for?",
                        "It's a flyer from the fashion club.", "The fashion club? How nice.",
                        "It's private.", "We don't have private things, do we?",
                        "It's about how well Ruka dresses.", "You notice how she dresses?")
                };
                case 4: return new[]
                {
                    Q(Ruka, AlibiContext.Placing, "Why are you leaving trash on the table? What is that?",
                        "A receipt from a bakery I heard was good.", "Good cake, huh? ...I might go. For myself!",
                        "Nothing. Don't look at it.", "Now I REALLY want to look at it.",
                        "It's for the cake Karuko loves.", "Why do you know what she loves?!"),
                    Q(Ruka, AlibiContext.Carrying, "What's with the scrap of paper? You're acting shifty.",
                        "I'm checking what I spent this week.", "Hmph. At least you're responsible.",
                        "I'm not shifty, you're loud.", "WHO'S loud?!",
                        "It fell out of Karuko's bag.", "You went through her bag?!")
                };
                case 5: return new[]
                {
                    Q(Karuko, AlibiContext.Placing, "Darling... my bag again? What are you hiding in there this time?",
                        "It's a surprise. If I tell you, I ruin it.", "A surprise for me... I'll wait, then.",
                        "You're seeing things.", "I see everything just fine.",
                        "I'm inviting both of you to the same place.", "Both... of us?"),
                    Q(Karuko, AlibiContext.Carrying, "First the bookmark, then the note... and now a card. Is something going on?",
                        "I've been planning something nice for you.", "All of this was for me?",
                        "You're overthinking it.", "Am I? I count things, you know.",
                        "Yes. I want you and Ruka to be friends.", "You did all this... for her?")
                };
                default: return new[]
                {
                    Q(Karuko, AlibiContext.Placing, "You're standing at someone else's table. Who are you tying that ribbon on, darling?",
                        "I'm helping the staff with a surprise. You're next.", "Next? ...Then I'll close my eyes already.",
                        "Nobody. Forget you saw it.", "I never forget what I see.",
                        "It's Ruka. She's here too.", "She's HERE?"),
                    Q(Karuko, AlibiContext.Carrying, "That isn't strawberry. Who is that for, darling?",
                        "The kitchen asked me to carry it. Yours is the best one.", "You're too kind to people. Come back quickly.",
                        "I'm just hungry.", "Two cakes hungry?",
                        "It's Ruka's order.", "...What did you say?"),
                    Q(Karuko, AlibiContext.Other, "You sit down, you stand up, you disappear. Is there someone else in this café?",
                        "I'm preparing something, and it has to be perfect for you.", "For me? ...Then I can wait a little longer.",
                        "I was in the bathroom.", "Four times?",
                        "Yes. Ruka is at the other table.", "The other table. I see."),
                    Q(Ruka, AlibiContext.Placing, "Hey! Who are you playing with ribbons with over there?!",
                        "I'm practising so I don't mess up yours.", "M-mine? You're doing one for me too?",
                        "Stop shouting, it's a café.", "I'll shout if I want to!",
                        "It's Karuko. Don't look.", "She's WHERE?!"),
                    Q(Ruka, AlibiContext.Carrying, "That's strawberry. I ordered chocolate! Who's that for?!",
                        "It's going back. I told them you deserve the good one.", "Heh. You bet I do. ...Thanks.",
                        "Stop asking so many questions.", "Then stop being so weird!",
                        "Karuko likes strawberry.", "Why is she in this conversation?!"),
                    Q(Ruka, AlibiContext.Other, "You keep running off! Is my company that bad?!",
                        "I keep running because I want today to go right.", "You're such an idiot. ...Fine. Hurry back.",
                        "You're being dramatic.", "I'll show you dramatic!",
                        "I have to check on Karuko.", "On WHO?!")
                };
            }
        }

        private static AlibiQuestion[] School()
        {
            return new[]
            {
                Q(Ruka, AlibiContext.Placing, "Hey! That's MY bag! What are you doing?!",
                    "Your bag was open. I closed it for you.", "O-oh. ...Thanks. But ask next time!",
                    "Nothing. It was in my way.", "It was sitting on MY desk!",
                    "I'm hiding an invitation. Karuko gets one too.", "KARUKO?!"),
                Q(Ruka, AlibiContext.Carrying, "What's that blue thing behind your back? Show me!",
                    "Homework. You really want to see it?", "Ew, no. Keep it.",
                    "It's private.", "Private?! From ME?!",
                    "It's a card. One for you, one for Karuko.", "One for WHO?!")
            };
        }

        public static AlibiQuestion[] Fallback()
        {
            return new[]
            {
                Q(Karuko, AlibiContext.Other, "You keep disappearing on me. Are you hiding from me, darling?",
                    "I was planning a surprise for you.", "A surprise? Now I can't stop smiling.",
                    "I just needed some space.", "Space... from me?",
                    "I was texting Ruka.", "...Ruka?"),
                Q(Ruka, AlibiContext.Other, "Where do you keep sneaking off to? N-not that I was looking for you!",
                    "I was looking for a snack for you.", "Oh. ...What kind of snack?",
                    "Nowhere. Relax.", "Don't tell me to relax!",
                    "I was calling Karuko.", "Unbelievable!")
            };
        }

        // Tiga soalan pertama sentiasa ditanya. Selebihnya hanya jika petunjuk pernah tertinggal.
        public static AlibiQuestion[] Finale()
        {
            return new[]
            {
                Final(Karuko, "You brought us both here. Why, darling?",
                    "Because you two have more in common than you think.", "In common... with her?",
                    "It was a coincidence.", "I don't believe in those.",
                    "I was tired of keeping you apart so I wouldn't get caught.", "Caught doing what?"),
                Final(Ruka, "Wait. That bookmark in her bag is MINE. Did you give it to her?!",
                    "She found it, and she said the owner had lovely taste.", "She... she said that?",
                    "Lots of people own that bookmark.", "It has my initials on it!",
                    "I stole it from you.", "You WHAT?!"),
                Final(Karuko, "And the song on the radio that day. Ruka, you were humming it. My favourite song.",
                    "She liked it before she knew it was yours.", "You really liked it, Ruka?",
                    "Everyone knows that song.", "Nobody knows that song.",
                    "I used your cassette behind your back.", "Behind my back..."),
                Final(Ruka, "Then who wrote that note about my clothes? The handwriting looks familiar.",
                    "Someone who thinks Karuko should see what I see in you.", "Y-you can't just say that out loud!",
                    "No idea.", "You're a terrible liar.",
                    "I wrote it to trick Karuko.", "So it was all a trick?!"),
                Final(Karuko, "One last question. All those times you looked so nervous... were you afraid of me?",
                    "I was afraid of losing either of you.", "...That's the first honest thing you've said all week.",
                    "A little.", "Only a little?",
                    "Yes. You scare me.", "I see. Then I'll give you a reason.")
            };
        }
    }
}
