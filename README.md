# TmScores

[![NuGet](https://img.shields.io/nuget/v/TmScores?style=for-the-badge&logo=nuget)](https://www.nuget.org/packages/TmScores/)
[![GitHub release](https://img.shields.io/github/v/release/BigBang1112/tm-scores?include_prereleases&style=for-the-badge&logo=github)](https://github.com/BigBang1112/tm-scores/releases)

TmScores is a .NET library for reading and writing Trackmania master server score files.

Score files are cached leaderboards and medal ranks used between TrackMania Forever and ManiaPlanet 3 versions of Trackmania (2008-2015).

The library targets .NET 8, 9, and 10. The normal `Deserialize` and `Serialize` methods work with the gzip-compressed files used by the game.

## Install

```sh
dotnet add package TmScores
```

## Read and write scores

Every score container has static `Deserialize` methods for a file path or `Stream`, and `Serialize` methods for a path or `Stream`.

```cs
using TmScores;

var scores = CampaignScores.Deserialize("UnitedRace104085.gz");

foreach (var league in scores)
{
    Console.WriteLine($"{league.Name}: {league.ChallengeScores.Length} maps");
}

scores.Serialize("output.gz");
```

Use the container that matches the source file:

| Container | Contents |
|---|---|
| `CampaignScores` | Campaign scores by zone or group, including map scores and medal leagues |
| `ChallengeScores` | Scores for one map, split by league |
| `GeneralScores` | League-wide skill points and high-score leaderboards |
| `LadderScores` | Ladder rankings, points, and player counts by league |

For example, read a standalone map-score file or a ladder file with the corresponding type:

```cs
var mapScores = ChallengeScores.Deserialize("BeySZdnfuSh4nHY5xztiXLmlrXe.gz");
var ladderScores = LadderScores.Deserialize("Multi104085.gz");
```

### Raw score streams

`DeserializeRaw` and `SerializeRaw` skip gzip compression. Use them only when the input or output is already an uncompressed score stream.

```cs
var scores = CampaignScores.DeserializeRaw("UnitedRace104085");
scores.SerializeRaw("output");
```

When you deserialize a gzip stream, its header timestamp is available through `Timestamp`. It is `null` when the timestamp cannot be read, such as from a non-seekable stream.

```cs
var scores = CampaignScores.Deserialize("UnitedRace104085.gz");
Console.WriteLine(scores.Timestamp);
```

## Create score data

The top-level containers and their nested score collections can be populated with collection initializers.

```cs
var scores = new ChallengeScores
{
    new Scores
    {
        LeagueName = "World",
        Skillpoints = [new RecordUnit<int>(1112, 1)],
        HighScores = [new HighScore(1, 1112, "bigbang1112", "BigBang1112")]
    }
};

scores.Serialize("challenge.gz");
```

`Scores.Skillpoints` is the ranking, stored as `RecordUnit<int>` values. `Score` is a time in map scores and skill points in `GeneralScores`, and `Count` is the number of players with it.

Each `HighScore` contains a rank, score, login, nickname, and optional `FilePath` and `GhostUrl` values. These two are only saved in version 8 of `CampaignScores` and `ChallengeScores`.

`CampaignScores` contains `CampaignLeague` items. Each league has `ChallengeScores` per map and `MedalLeagues` per league. Medal data is split into `Race`, `Puzzle`, `Platform`, and `Stunts` play modes.

### Ranking order

Each ranking tells the game which score is the best.

| Ranking | Default order | Change it with |
|---|---|---|
| Map scores | `ScoreOrder.LowestFirst` | `Scores.SkillpointsOrder` |
| `GeneralScores` | `ScoreOrder.HighestFirst` | `Scores.SkillpointsOrder` |
| Medals | `ScoreOrder.HighestFirst` | `CampaignMedalPlayMode.Order` |

**Sort the entries in the same order before you save them.** The special values `-1` and `-2` count as the highest scores, with `-1` above `-2`.

### Group scores

Zones are the items of `ChallengeScores`, and player groups are in `GroupScores`. You can leave it empty.

```cs
scores.GroupScores.Add(new Scores { LeagueName = "My group" });
```

### TrackMania Forever and ManiaPlanet 3

`CampaignScores` and `ChallengeScores` have a `Version`. Version 7 is the default and works with TrackMania Forever. Version 8 is for ManiaPlanet 3, which also expects the file path and ghost URL of each high score.

```cs
scores.Version = 8;
scores.Serialize("challenge.gz");
```

`CampaignScores` files store their version, so it's set when you read one. **`ChallengeScores` files don't, so pass the version when you read one from ManiaPlanet 3:**

```cs
var mapScores = ChallengeScores.Deserialize("challenge.gz", version: 8);
```

## Showcase

A simple scores file viewer and editor is available at [bigbang1112.github.io/tm-scores](https://bigbang1112.github.io/tm-scores/).

## Build

```sh
dotnet build TmScores.slnx
dotnet test TmScores.slnx
```

## Thanks

Goes to Ondra, Mystixor, Mebe, and Zai for sending me their old ManiaPlanet 3 score files, as they are very rare now due to their location in the hidden ProgramData folder. These archives helped to resolve some parsing issues too!
