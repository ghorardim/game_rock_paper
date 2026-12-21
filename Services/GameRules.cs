namespace game_rock_paper.Services;

public static class GameRules{
    public static string GetResult(int player, int computer, int n){
        int distance = (player - computer + n) % n;
        if (distance == 0) return "Draw";
        return distance <= n / 2 ? "Win" : "Loss";
    }

    public static List<string> GetWinningMoves(string[] moves, int target){
        var winners = new List<string>();
        for(int i = 0; i < moves.Length; i++){
            if (GetResult(i, target, moves.Length) == "Win"){
                winners.Add(moves[i]);
            }
        }

        return winners;
    }

    public static List<string> GenerateRules(string[] moves){
        var rules = new List<string>();

        for(int i = 0; i < moves.Length; i++){
            var winners = GetWinningMoves(moves, i);
            rules.Add($"{moves[i]} loses to {string.Join(", ", winners)}");
        }

        return rules;
    }
}