using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc;
using System.Text.Json;
using Syllabore;

namespace game_rock_paper.Pages;

public class SettingsModel : PageModel
{
    public string[] Moves { get; set; } = new[] { "Rock", "Paper", "Scissors" };
    public string Error { get; set; } = "";

    public void OnGet(){
        var saved = HttpContext.Session.GetString("moves");
        if (saved != null) Moves = JsonSerializer.Deserialize<string[]>(saved)!;
    }

    public IActionResult OnPostGenerateMoves([FromBody] string[] existingNames){
        if (existingNames == null)return BadRequest();

        var generator = new NameGenerator();
        var used = new HashSet<string>(existingNames.Select(x => (x ?? "").Trim()),StringComparer.OrdinalIgnoreCase);
        var names = new List<string>();

        for (int i = 0; i < 500 && names.Count < 2; i++){
            string name = generator.Next().Trim();
            if (!string.IsNullOrWhiteSpace(name) && used.Add(name)) names.Add(name);
        }

        if (names.Count < 2) return StatusCode(503);

        return new JsonResult(names);
    }

    public IActionResult OnPost(string[] moves){
        Moves = moves.Select(m => (m ?? "").Trim()).ToArray();

        if (Moves.Length < 3 || Moves.Length % 2 == 0){
            Error = "At least 3 and an odd number of moves required.";
            return Page();
        }

        if (Moves.Any(string.IsNullOrWhiteSpace) || Moves.Distinct(StringComparer.OrdinalIgnoreCase).Count() != Moves.Length){
            Error = "Move names must be unique and non-empty.";
            return Page();
        }

        HttpContext.Session.SetString(
            "moves", JsonSerializer.Serialize(Moves)
        );
        HttpContext.Session.Remove("computer");
        HttpContext.Session.Remove("key");

        return RedirectToPage("/Index");
    }

}