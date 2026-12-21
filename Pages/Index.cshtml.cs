using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using game_rock_paper.Services;
using System.Threading.RateLimiting;

namespace game_rock_paper.Pages;

public class IndexModel : PageModel
{
    public string[] Moves { get; set; } = { "Rock", "Paper", "Scissors"};
    public string Result { get; set; } = "";
    public string Outcome { get; set; } = "";
    public string Hmac { get; set; } = "";
    public string RevealedKey { get; set; } = "";
    public string ComputerMove { get; set; } = "";
    private readonly AiHelpService _aiHelpService;

    public IndexModel(AiHelpService aiHelpService){
        _aiHelpService = aiHelpService;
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

        Outcome = GameRules.GetResult(player.Value, computer.Value, Moves.Length);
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

    public async Task<IActionResult> OnPostAskAiAsync([FromForm] string? question, [FromServices] PartitionedRateLimiter<string> limiter){
        if (string.IsNullOrWhiteSpace(question)){
            return BadRequest("Please enter a question.");
        }

        using var lease = limiter.AttemptAcquire(HttpContext.Session.Id);

        if (!lease.IsAcquired){
            return new JsonResult(new
            {
                answer = "Too many questions. Please try again in a minute."
            })
            {
                StatusCode = 429
            };
        }

        LoadMoves();

        var answer = await _aiHelpService.AskAsync(question, Moves);
        return new JsonResult(new { answer });
    }
}
