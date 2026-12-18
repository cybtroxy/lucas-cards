using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace LucasCards
{
    public sealed class CardDefinition
    {
        public string Id = "";
        public string Name = "";
        public string Type = "";
        public string ClassName = "";
        public int Level;
        public string Rarity = "";
        public double DropRate;
        public int Atk;
        public int Hp;
        public string Art = "";
        public string ArtUrl = "";

        public CardDefinition Clone()
        {
            return new CardDefinition
            {
                Id = Id,
                Name = Name,
                Type = Type,
                ClassName = ClassName,
                Level = Level,
                Rarity = Rarity,
                DropRate = DropRate,
                Atk = Atk,
                Hp = Hp,
                Art = Art,
                ArtUrl = ArtUrl,
            };
        }
    }

    public static class CardCatalog
    {
        public static List<CardDefinition> Parse(string json)
        {
            if (string.IsNullOrEmpty(json)) throw new FormatException("Empty card catalog.");
            var cards = new List<CardDefinition>();
            int i = 0;
            Skip(json, ref i);
            Expect(json, ref i, '[');
            while (true)
            {
                Skip(json, ref i);
                if (i >= json.Length) throw new FormatException("Catalog ended inside the array.");
                if (json[i] == ']') break;
                if (json[i] == ',')
                {
                    i++;
                    continue;
                }
                cards.Add(ReadCard(json, ref i));
            }
            return cards;
        }

        public static Dictionary<string, CardDefinition> Index(IReadOnlyList<CardDefinition> cards)
        {
            var map = new Dictionary<string, CardDefinition>(cards.Count);
            for (int i = 0; i < cards.Count; i++) map[cards[i].Id] = cards[i];
            return map;
        }

        static CardDefinition ReadCard(string json, ref int i)
        {
            Expect(json, ref i, '{');
            var card = new CardDefinition();
            while (true)
            {
                Skip(json, ref i);
                if (json[i] == '}')
                {
                    i++;
                    break;
                }
                if (json[i] == ',')
                {
                    i++;
                    continue;
                }
                string key = ReadString(json, ref i);
                Skip(json, ref i);
                Expect(json, ref i, ':');
                Skip(json, ref i);
                if (json[i] == '"') AssignText(card, key, ReadString(json, ref i));
                else AssignNumber(card, key, ReadNumber(json, ref i));
            }
            return card;
        }

        static void AssignText(CardDefinition card, string key, string value)
        {
            switch (key)
            {
                case "id": card.Id = value; break;
                case "name": card.Name = value; break;
                case "type": card.Type = value; break;
                case "class": card.ClassName = value; break;
                case "rarity": card.Rarity = value; break;
                case "art": card.Art = value; break;
                case "art_url": card.ArtUrl = value; break;
            }
        }

        static void AssignNumber(CardDefinition card, string key, double value)
        {
            switch (key)
            {
                case "level": card.Level = (int)value; break;
                case "dropRate": card.DropRate = value; break;
                case "atk": card.Atk = (int)value; break;
                case "hp": card.Hp = (int)value; break;
            }
        }

        static string ReadString(string json, ref int i)
        {
            Expect(json, ref i, '"');
            var sb = new StringBuilder();
            while (i < json.Length)
            {
                char c = json[i++];
                if (c == '"') return sb.ToString();
                if (c != '\\')
                {
                    sb.Append(c);
                    continue;
                }
                if (i >= json.Length) break;
                char e = json[i++];
                switch (e)
                {
                    case '"':
                    case '\\':
                    case '/': sb.Append(e); break;
                    case 'b': sb.Append('\b'); break;
                    case 'f': sb.Append('\f'); break;
                    case 'n': sb.Append('\n'); break;
                    case 'r': sb.Append('\r'); break;
                    case 't': sb.Append('\t'); break;
                    case 'u':
                        if (i + 4 > json.Length) throw new FormatException("Bad unicode escape.");
                        sb.Append((char)int.Parse(json.Substring(i, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture));
                        i += 4;
                        break;
                    default: sb.Append(e); break;
                }
            }
            throw new FormatException("Unclosed string in catalog.");
        }

        static double ReadNumber(string json, ref int i)
        {
            int start = i;
            while (i < json.Length)
            {
                char c = json[i];
                if ((c >= '0' && c <= '9') || c == '-' || c == '+' || c == '.' || c == 'e' || c == 'E') i++;
                else break;
            }
            return double.Parse(json.Substring(start, i - start), CultureInfo.InvariantCulture);
        }

        static void Skip(string json, ref int i)
        {
            while (i < json.Length && char.IsWhiteSpace(json[i])) i++;
        }

        static void Expect(string json, ref int i, char c)
        {
            if (i >= json.Length || json[i] != c) throw new FormatException("Expected '" + c + "' in catalog.");
            i++;
        }
    }
}
