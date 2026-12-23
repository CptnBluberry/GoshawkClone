using System;
using System.Collections.Generic;
using System.Linq;

namespace CBE_Speaker_Manager.Services.Import;

/// <summary>
/// Maps common nicknames to their formal names
/// </summary>
public static class NicknameMapper
{
    private static readonly Dictionary<string, List<string>> NicknameToFormal = new(StringComparer.OrdinalIgnoreCase)
    {
        { "Robert", new List<string> { "bob", "rob", "bobby", "robbie" } },
        { "Richard", new List<string> { "dick", "rick", "ricky", "rich" } },
        { "William", new List<string> { "bill", "will", "billy", "willie" } },
        { "James", new List<string> { "jim", "jimmy", "jamie" } },
        { "Michael", new List<string> { "mike", "mikey" } },
        { "Christopher", new List<string> { "chris", "kit" } },
        { "Elizabeth", new List<string> { "beth", "betty", "liz", "eliza" } },
        { "Katherine", new List<string> { "kate", "katie", "cathy", "kathy" } },
        { "Margaret", new List<string> { "maggie", "peggy", "meg" } },
        { "Jennifer", new List<string> { "jen", "jenny" } },
        { "Daniel", new List<string> { "dan", "danny" } },
        { "Patrick", new List<string> { "pat", "patty" } },
        { "Charles", new List<string> { "chuck", "charlie" } },
        { "Thomas", new List<string> { "tom", "tommy" } },
        { "Barbara", new List<string> { "barb", "barbie" } },
        { "Anthony", new List<string> { "tony" } },
        { "Steven", new List<string> { "steve" } },
        { "Matthew", new List<string> { "matt" } },
        { "Joseph", new List<string> { "joe", "joey" } },
        { "Edward", new List<string> { "ed", "eddie", "ted" } },
        { "Donald", new List<string> { "don", "donnie" } },
        { "Kenneth", new List<string> { "ken", "kenny" } },
        { "Ronald", new List<string> { "ron", "ronnie" } },
        { "Deborah", new List<string> { "debbie", "deb" } },
        { "Sandra", new List<string> { "sandy", "sandi" } },
        { "Kimberly", new List<string> { "kim" } },
        { "Kristine", new List<string> { "kris", "kristen" } },
        { "Jessica", new List<string> { "jess", "jessie" } },
        { "Amanda", new List<string> { "amy", "mandy" } },
        { "Rachel", new List<string> { "rach" } },
        { "Nicole", new List<string> { "nicki", "nicky" } },
        { "Laura", new List<string> { "lori" } },
        { "Victoria", new List<string> { "vicki", "vicky" } },
        { "Dorothy", new List<string> { "dot", "dottie" } },
        { "Patricia", new List<string> { "pat", "patty", "trish" } },
        { "Vincent", new List<string> { "vince" } },
        { "Marcus", new List<string> { "marc", "mark" } },
        { "Rimvydas", new List<string> { "rim" } },
        { "Brian", new List<string> { "bri" } },
        { "David", new List<string> { "dave" } },
        { "Gregory", new List<string> { "greg" } },
        { "Jeffrey", new List<string> { "jeff" } },
        { "Scott", new List<string> { "scotty" } },
        { "Eric", new List<string> { "erick", "erik" } },
        { "Jason", new List<string> { "jay" } },
        { "Nathan", new List<string> { "nate" } },
        { "Benjamin", new List<string> { "ben", "benny" } },
        { "Samuel", new List<string> { "sam", "sammy" } },
        { "Alexander", new List<string> { "alex", "alec" } },
        { "Nicholas", new List<string> { "nick", "nicky" } },
        { "Jeremy", new List<string> { "jer", "jerry" } },
        { "Walter", new List<string> { "walt" } },
        { "Peter", new List<string> { "pete" } },
        { "Henry", new List<string> { "hank" } },
        { "Douglas", new List<string> { "doug" } },
        { "Albert", new List<string> { "al" } },
        { "Timothy", new List<string> { "tim", "timmy" } },
        { "Carolyn", new List<string> { "carol", "carrie" } },
        { "Janet", new List<string> { "janie" } },
        { "Mary", new List<string> { "marie", "molly" } },
        { "Kathleen", new List<string> { "kate", "kathy" } },
        { "Angela", new List<string> { "angel" } },
        { "Rebecca", new List<string> { "becky" } },
        { "Pamela", new List<string> { "pam" } },
        { "Emma", new List<string> { "em" } },
        { "Olivia", new List<string> { "liv" } },
        { "Sophia", new List<string> { "sophie" } },
        { "Isabella", new List<string> { "bella" } },
        { "Abigail", new List<string> { "abby" } },
        { "Emily", new List<string> { "em" } },
        { "Madison", new List<string> { "maddie" } },
        { "Lillian", new List<string> { "lily" } },
        { "Eleanor", new List<string> { "ellie" } },
        { "Natalie", new List<string> { "nat" } },
        { "Caroline", new List<string> { "caro", "carol" } },
        { "Penelope", new List<string> { "penny" } },
        { "Samantha", new List<string> { "sam", "sammy" } },
        { "Willow", new List<string> { "will" } },
        { "Valentina", new List<string> { "val" } },
        { "Josephine", new List<string> { "josie" } },
        { "Juliette", new List<string> { "juliet", "jules" } },
        { "Alexis", new List<string> { "lexi" } },
        { "Madeline", new List<string> { "maddie" } },
        { "Valerie", new List<string> { "val" } },
        { "Delilah", new List<string> { "del" } },
        { "Evelyn", new List<string> { "evie" } },
        { "Allison", new List<string> { "ali", "allie" } },
        { "Gabriella", new List<string> { "gabi" } },
        { "Arabella", new List<string> { "ara", "bell" } },
        { "Ariana", new List<string> { "ari" } },
        { "Mckenzie", new List<string> { "kenzie" } },
        { "Callie", new List<string> { "calli" } },
        { "Bailey", new List<string> { "bailie" } },
        { "Mackenzie", new List<string> { "kenzie" } },
        { "Giselle", new List<string> { "gigi" } },
        { "Amelia", new List<string> { "emily", "milly" } },
        { "Elena", new List<string> { "lena" } },
        { "Arianna", new List<string> { "ari" } },
        { "Vivian", new List<string> { "viv" } },
        { "Kayla", new List<string> { "kay" } },
        { "Brianna", new List<string> { "bri" } },
        { "Natasha", new List<string> { "tasha", "nat" } },
        { "Monica", new List<string> { "moni" } },
        { "Veronica", new List<string> { "roni" } },
        { "Tiffany", new List<string> { "tif" } },
        { "Melissa", new List<string> { "mel" } },
        { "Shannon", new List<string> { "shann" } },
        { "Christine", new List<string> { "cris", "tina" } },
        { "Cindy", new List<string> { "cindy" } },
        { "Cynthia", new List<string> { "cindy" } },
        { "Alexandra", new List<string> { "alex", "andra" } },
        { "Corinne", new List<string> { "cori" } },
        { "Teresa", new List<string> { "teri", "terri", "tee" } },
        { "Ann", new List<string> { "anne", "anna" } },
        { "Jamie", new List<string> { "james" } },
        { "Melinda", new List<string> { "mel", "linda" } },
        { "Genevieve", new List<string> { "gene" } },
        { "Christi", new List<string> { "christy" } },
        { "Ramona", new List<string> { "mona" } },
        { "Darlene", new List<string> { "darl" } },
        { "Tanya", new List<string> { "tan" } },
        { "Kendra", new List<string> { "kendra" } },
        { "Brandie", new List<string> { "brandi" } },
        { "Brittany", new List<string> { "britt" } },
        { "Priscilla", new List<string> { "cilla" } },
        { "Dana", new List<string> { "dana" } },
        { "Kristen", new List<string> { "kris" } },
        { "Vanessa", new List<string> { "nessa" } },
        { "Johanna", new List<string> { "hanna", "jo" } },
        { "Charlene", new List<string> { "char" } },
        { "Sandi", new List<string> { "sandi" } },
        { "Carrie", new List<string> { "carrie", "karen" } },
        { "Miranda", new List<string> { "miri" } },
        { "Dawn", new List<string> { "dawn" } },
        { "Kristin", new List<string> { "kris" } },
        { "Cathey", new List<string> { "cathy" } },
        { "Monique", new List<string> { "mon" } },
        { "Robin", new List<string> { "robin" } },
        { "Roxanne", new List<string> { "roxie" } },
        { "Becky", new List<string> { "becky" } },
        { "Tammie", new List<string> { "tami", "tammy" } },
        { "Tammy", new List<string> { "tammy", "tam" } },
        { "Diane", new List<string> { "di" } },
        { "Martha", new List<string> { "marty" } },
        { "Adrienne", new List<string> { "adri" } },
        { "Wendi", new List<string> { "wendy" } },
        { "Gabrielle", new List<string> { "gabi" } },
        { "Renee", new List<string> { "ren" } },
        { "Denise", new List<string> { "deni" } },
        { "Tamika", new List<string> { "tami" } },
        { "Alana", new List<string> { "alan" } },
        { "Whitney", new List<string> { "whit" } },
        { "Dominique", new List<string> { "dom" } },
        { "Andrea", new List<string> { "dre", "andy" } },
        { "Yvonne", new List<string> { "vonnie" } },
        { "Jeanne", new List<string> { "jean" } },
        { "Kim", new List<string> { "kim" } },
        { "Katrina", new List<string> { "kat", "trina" } },
        { "Tracy", new List<string> { "tracy" } },
        { "Kay", new List<string> { "kaye" } },
        { "Marjorie", new List<string> { "marge", "maggie" } },
        { "Kathy", new List<string> { "kathy" } },
        { "Rochelle", new List<string> { "roche" } },
        { "Gina", new List<string> { "gina" } },
        { "Marian", new List<string> { "marian" } },
        { "Cathy", new List<string> { "cathy" } },
        { "Connie", new List<string> { "connie" } },
        { "Florence", new List<string> { "flo" } },
        { "Troy", new List<string> { "troy" } },
        { "Nancy", new List<string> { "nancy" } },
        { "Debra", new List<string> { "deb", "debbie" } },
        { "Stephanie", new List<string> { "steph" } },
        { "Michelle", new List<string> { "mich", "shell" } },
        { "Sharon", new List<string> { "sharon" } },
        { "Lisa", new List<string> { "lisa" } },
        { "Karen", new List<string> { "karen", "kari" } },
        { "Donna", new List<string> { "donna" } },
        { "Sara", new List<string> { "sara" } },
        { "Marie", new List<string> { "marie" } }
    };

    public static bool IsNicknameOf(string nickname, string formalName)
    {
        if (string.IsNullOrWhiteSpace(nickname) || string.IsNullOrWhiteSpace(formalName))
            return false;

        nickname = nickname.Trim().ToLower();
        formalName = formalName.Trim().ToLower();

        if (nickname == formalName)
            return true;

        if (NicknameToFormal.TryGetValue(formalName, out var nicknames))
        {
            return nicknames.Contains(nickname, StringComparer.OrdinalIgnoreCase);
        }

        return false;
    }

    public static string GetCanonicalName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            return name;

        name = name.Trim();

        foreach (var kvp in NicknameToFormal)
        {
            if (kvp.Value.Contains(name.ToLower(), StringComparer.OrdinalIgnoreCase))
            {
                return kvp.Key;
            }
        }

        return name;
    }

    public static bool TryGetFormalName(string nickname, out string formalName)
    {
        if (string.IsNullOrWhiteSpace(nickname))
        {
            formalName = nickname;
            return false;
        }

        nickname = nickname.Trim();

        foreach (var kvp in NicknameToFormal)
        {
            if (kvp.Value.Contains(nickname.ToLower(), StringComparer.OrdinalIgnoreCase))
            {
                formalName = kvp.Key;
                return true;
            }
        }

        formalName = nickname;
        return false;
    }

    public static bool AreNameVariants(string name1, string name2)
    {
        if (string.IsNullOrWhiteSpace(name1) || string.IsNullOrWhiteSpace(name2))
            return false;

        var firstName1 = ExtractFirstName(name1);
        var firstName2 = ExtractFirstName(name2);

        if (string.IsNullOrWhiteSpace(firstName1) || string.IsNullOrWhiteSpace(firstName2))
            return false;

        if (string.Equals(firstName1, firstName2, StringComparison.OrdinalIgnoreCase))
            return true;

        return IsNicknameOf(firstName1, firstName2) || IsNicknameOf(firstName2, firstName1);
    }

    private static string ExtractFirstName(string fullName)
    {
        if (string.IsNullOrWhiteSpace(fullName))
            return fullName;

        var parts = fullName.Trim().Split(' ');
        return parts.Length > 0 ? parts[0] : fullName;
    }
}
