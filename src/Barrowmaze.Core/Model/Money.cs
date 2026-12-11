namespace Barrowmaze.Core.Model;

public enum Coin { Copper, Silver, Electrum, Gold, Platinum }

public readonly record struct Money(int Amount, Coin Coin = Coin.Gold)
{
    public static string Abbreviation(Coin coin) => coin switch
    {
        Coin.Copper => "cp",
        Coin.Silver => "sp",
        Coin.Electrum => "ep",
        Coin.Gold => "gp",
        Coin.Platinum => "pp",
        _ => "?",
    };

    public override string ToString() => $"{Amount:N0}{Abbreviation(Coin)}";
}
