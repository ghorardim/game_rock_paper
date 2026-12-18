using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace game_rock_paper.Pages;

public class IndexModel : PageModel
{
    public string[] Moves { get; set; } = { "Rock", "Paper", "Scissors"};
    public string Result { get; set; } = "";
    public string Outcome { get; set; } = "";
    public string Hmac { get; set; } = "";
    public string RevealedKey { get; set; } = "";
    public string ComputerMove { get; set; } = "";

    string GetResult(int player, int computer, int n){
        int distance = (player - computer + n) % n;
        if (distance == 0) return "Draw";
        else if (distance <= n / 2) return "Win";
        else return "Loss";
    }

    private void LoadMoves(){
        var saved = HttpContext.Session.GetString("moves");

        if (saved != null) Moves = JsonSerializer.Deserialize<string[]>(saved)!;
    }
    public void OnPost(int? player, string? commitment){
        LoadMoves();
        var computer = HttpContext.Session.GetInt32("computer");
        var key = HttpContext.Session.GetString("key");

        if (player == null || player < 0 || player >= Moves.Length || computer == null || computer < 0 || computer >= Moves.Length || key == null){
            Result = "Start a new round.";
            return;
        }

        byte[] message = Encoding.UTF8.GetBytes(Moves[computer.Value]);

        Hmac = Convert.ToHexString(HMACSHA256.HashData(Convert.FromHexString(key), message));

        if (Hmac != commitment){
            Result = "Round expired. Start a new round.";
            return;
        }

        RevealedKey = key;
        ComputerMove = Moves[computer.Value];

        Outcome = GetResult(player.Value, computer.Value, Moves.Length);
        Result = $"You: {Moves[player.Value]}, Computer: {Moves[computer.Value]}, Result: {Outcome}";

        HttpContext.Session.Remove("computer");
        HttpContext.Session.Remove("key");
    }
    public void OnGet(){
        LoadMoves();
        int computer = RandomNumberGenerator.GetInt32(Moves.Length);
        byte[] key = RandomNumberGenerator.GetBytes(32);
        byte[] message = Encoding.UTF8.GetBytes(Moves[computer]);

        Hmac = Convert.ToHexString(HMACSHA256.HashData(key, message));

        HttpContext.Session.SetInt32("computer", computer);
        HttpContext.Session.SetString("key", Convert.ToHexString(key));
    }
}
