using QuestBooking.Constants.Database;
using QuestBooking.Context.Contracts;
using QuestBooking.Entities.Catalog;
using QuestBooking.Entities.Contracts;
using QuestBooking.Entities.Scheduling;
using QuestBooking.Repositories.Contracts.Models;
using QuestBooking.Repositories.Contracts.ReadRepositories;
using QuestBooking.Repositories.Contracts.WriteRepositories;
using QuestBooking.Services.Contracts.Exceptions;
using QuestBooking.Services.Contracts.Models.Catalog;
using QuestBooking.Services.Contracts.Models.Common;
using QuestBooking.Services.Contracts.Models.Scheduling;
using QuestBooking.Services.Contracts.Services;
using QuestBooking.Services.Infrastructure;

namespace QuestBooking.Services.Services;

internal sealed class CatalogService(
    ICatalogReadRepository read, ICatalogWriteRepository write, IUnitOfWork work,
    CursorCodec cursors, TimeProvider clock) : ICatalogService
{
    public Task<Page<T>> ListAsync<T>(PageRequest page, Caller? admin, CancellationToken ct) where T : class =>
        typeof(T) switch
        {
            var t when t == typeof(LocationModel) => ListAsync<Location, T>(page, admin, ct),
            var t when t == typeof(DifficultyModel) => ListAsync<Difficulty, T>(page, admin, ct),
            var t when t == typeof(GenreModel) => ListAsync<Genre, T>(page, admin, ct),
            var t when t == typeof(QuestModel) => ListAsync<Quest, T>(page, admin, ct),
            var t when t == typeof(SessionModel) => ListAsync<Session, T>(page, admin, ct),
            _ => throw new ArgumentOutOfRangeException(nameof(T))
        };

    private async Task<Page<T>> ListAsync<TEntity, T>(PageRequest page, Caller? admin, CancellationToken ct)
        where TEntity : CatalogEntity where T : class
    {
        if (admin is not null)
            EnsureAdmin(admin);
        var scope = CursorCodec.Scope(typeof(T).Name, admin?.Id);
        var after = cursors.Read(page, scope, typeof(TEntity) == typeof(Session));
        var entities = await read.ListAsync<TEntity>(admin is not null, after, page.Limit + 1, ct);
        return cursors.Page(entities, page.Limit, scope, Map<T>, Key);
    }

    public Task<Versioned<T>> GetAsync<T>(Guid id, bool admin, CancellationToken ct) where T : class =>
        typeof(T) switch
        {
            var t when t == typeof(LocationModel) => GetAsync<Location, T>(id, admin, ct),
            var t when t == typeof(DifficultyModel) => GetAsync<Difficulty, T>(id, admin, ct),
            var t when t == typeof(GenreModel) => GetAsync<Genre, T>(id, admin, ct),
            var t when t == typeof(QuestModel) => GetAsync<Quest, T>(id, admin, ct),
            var t when t == typeof(SessionModel) => GetAsync<Session, T>(id, admin, ct),
            _ => throw new ArgumentOutOfRangeException(nameof(T))
        };

    private async Task<Versioned<T>> GetAsync<TEntity, T>(Guid id, bool admin, CancellationToken ct)
        where TEntity : CatalogEntity where T : class
    {
        Validation.Id(id);
        var item = await read.FindAsync<TEntity>(id, admin, ct) ?? throw Missing();
        return Version<T>(item);
    }

    public async Task<Page<QuestModel>> ListQuestsAsync(QuestQuery query, PageRequest page, CancellationToken ct)
    {
        var city = Validation.Optional(query.City, 200);
        if (query.DifficultyId == Guid.Empty || query.GenreId == Guid.Empty)
            throw Validation.Invalid();

        var scope = CursorCodec.Scope("public-quests", city?.ToLowerInvariant(), query.DifficultyId, query.GenreId);
        var after = cursors.Read(page, scope);
        var rows = await read.ListQuestsAsync(new QuestFilter(city, query.DifficultyId, query.GenreId),
            after, page.Limit + 1, ct);
        return cursors.Page(rows, page.Limit, scope, Map<QuestModel>, Key);
    }

    public async Task<Page<SessionModel>> ListAvailableSessionsAsync(Guid questId, DateTimeOffset from,
        DateTimeOffset to, PageRequest page, CancellationToken ct)
    {
        Validation.Id(questId);
        if (from >= to || to - from > TimeSpan.FromDays(31))
            throw Validation.Invalid();
        var scope = CursorCodec.Scope("public-sessions", questId, from, to);
        var after = cursors.Read(page, scope, true);
        _ = await read.FindAsync<Quest>(questId, false, ct) ?? throw Missing();
        var rows = await read.ListAvailableSessionsAsync(questId, from, to, clock.GetUtcNow(),
            after, page.Limit + 1, ct);
        return cursors.Page(rows, page.Limit, scope, Map<SessionModel>, Key);
    }

    public async Task<Versioned<T>> CreateAsync<T>(object input, Caller admin, CancellationToken ct) where T : class
    {
        EnsureAdmin(admin);
        try
        {
            var entity = await work.CommitAsync(async (now, token) =>
            {
                CatalogEntity item = input switch
                {
                    LocationInput => new Location(),
                    NameInput when typeof(T) == typeof(DifficultyModel) => new Difficulty(),
                    NameInput when typeof(T) == typeof(GenreModel) => new Genre(),
                    QuestInput => new Quest(),
                    SessionInput => new Session(),
                    _ => throw new ArgumentOutOfRangeException(nameof(input))
                };
                await ApplyAsync(item, input, now, token);
                Add(item);
                return item;
            }, AuditActor.Admin(admin.Id), ct);
            return Version<T>(entity);
        }
        catch (StorageConflictException error)
        {
            throw Translate(error);
        }
    }

    public Task<Versioned<T>> UpdateAsync<T>(Guid id, uint version, object input, Caller admin, CancellationToken ct)
        where T : class => ChangeAsync<T>(id, version, input, admin, ct);

    public async Task ArchiveAsync<T>(Guid id, uint version, Caller admin, CancellationToken ct) where T : class =>
        _ = await ChangeAsync<T>(id, version, null, admin, ct);

    private Task<Versioned<T>> ChangeAsync<T>(Guid id, uint version, object? input, Caller admin,
        CancellationToken ct) where T : class => typeof(T) switch
    {
        var t when t == typeof(LocationModel) => ChangeAsync<Location, T>(id, version, input, admin, ct),
        var t when t == typeof(DifficultyModel) => ChangeAsync<Difficulty, T>(id, version, input, admin, ct),
        var t when t == typeof(GenreModel) => ChangeAsync<Genre, T>(id, version, input, admin, ct),
        var t when t == typeof(QuestModel) => ChangeAsync<Quest, T>(id, version, input, admin, ct),
        var t when t == typeof(SessionModel) => ChangeAsync<Session, T>(id, version, input, admin, ct),
        _ => throw new ArgumentOutOfRangeException(nameof(T))
    };

    private async Task<Versioned<T>> ChangeAsync<TEntity, T>(Guid id, uint version, object? input,
        Caller admin, CancellationToken ct) where TEntity : CatalogEntity where T : class
    {
        EnsureAdmin(admin);
        Validation.Id(id);
        try
        {
            var item = await work.CommitAsync(async (now, token) =>
            {
                var current = await write.FindAsync<TEntity>(id, token) ?? throw Missing();
                if (current.Version != version)
                    throw new ScenarioException("etag_mismatch");
                if (input is null)
                {
                    if (await write.InUseAsync(current, token))
                        throw new ScenarioException("resource_in_use");
                    current.DeletedAt = now;
                }
                else
                {
                    await ApplyAsync(current, input, now, token);
                }
                return current;
            }, AuditActor.Admin(admin.Id), ct);
            return Version<T>(item);
        }
        catch (StorageConflictException error) when (error.Kind == StorageConflict.Concurrency)
        {
            _ = await read.FindAsync<TEntity>(id, true, ct) ?? throw Missing();
            throw new ScenarioException("etag_mismatch");
        }
        catch (StorageConflictException error)
        {
            throw Translate(error);
        }
    }

    private async Task ApplyAsync(CatalogEntity entity, object input, DateTimeOffset now, CancellationToken ct)
    {
        switch (entity, input)
        {
            case (Location location, LocationInput model):
                location.Name = Validation.Text(model.Name, 200);
                location.City = Validation.Text(model.City, 200);
                location.Address = Validation.Text(model.Address, 500);
                location.Metro = Validation.Optional(model.Metro, 200);
                location.MapUrl = Validation.Optional(model.MapUrl, 2048);
                location.ContactPhone = Validation.Optional(model.ContactPhone, 40);
                if (location.MapUrl is { } url &&
                    (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps))
                    throw Validation.Invalid();
                break;
            case (Difficulty difficulty, NameInput model):
                difficulty.Name = Validation.Text(model.Name, 200);
                break;
            case (Genre genre, NameInput model):
                genre.Name = Validation.Text(model.Name, 200);
                break;
            case (Quest quest, QuestInput model):
                await ApplyQuestAsync(quest, model, ct);
                break;
            case (Session session, SessionInput model):
                Validation.Id(model.QuestId);
                if (model.StartsAt <= now || model.PriceKopecks < 0)
                    throw Validation.Invalid();
                if (!await write.ExistsAsync<Quest>(model.QuestId, ct))
                    throw Missing();
                session.QuestId = model.QuestId;
                session.StartsAt = model.StartsAt;
                session.PriceKopecks = model.PriceKopecks;
                session.IsOpen = model.IsOpen;
                break;
            case (Session session, UpdateSessionInput model):
                if (model.PriceKopecks < 0)
                    throw Validation.Invalid();
                session.PriceKopecks = model.PriceKopecks;
                session.IsOpen = model.IsOpen;
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(input));
        }
    }

    private async Task ApplyQuestAsync(Quest quest, QuestInput model, CancellationToken ct)
    {
        Validation.Id(model.LocationId);
        Validation.Id(model.DifficultyId);
        if (model.DurationMinutes <= 0 || model.MinPlayers <= 0 || model.MaxPlayers < model.MinPlayers ||
            model.MinAge < 0 || model.GenreIds is null || model.GenreIds.Contains(Guid.Empty) ||
            model.GenreIds.Distinct().Count() != model.GenreIds.Length)
            throw Validation.Invalid();
        if (!await write.ExistsAsync<Location>(model.LocationId, ct) ||
            !await write.ExistsAsync<Difficulty>(model.DifficultyId, ct) ||
            await write.CountGenresAsync(model.GenreIds, ct) != model.GenreIds.Length)
            throw Missing();

        quest.LocationId = model.LocationId;
        quest.DifficultyId = model.DifficultyId;
        quest.Title = Validation.Text(model.Title, 200);
        quest.Description = Validation.Optional(model.Description, 8000);
        quest.DurationMinutes = model.DurationMinutes;
        quest.MinPlayers = model.MinPlayers;
        quest.MaxPlayers = model.MaxPlayers;
        quest.MinAge = model.MinAge;
        quest.HasActors = model.HasActors;
        quest.IsActive = model.IsActive;
        if (quest.Id == Guid.Empty)
            foreach (var id in model.GenreIds)
                quest.Genres.Add(new QuestGenre { GenreId = id });
        else
            write.ReplaceGenres(quest, model.GenreIds);
    }

    private void Add(CatalogEntity item)
    {
        switch (item)
        {
            case Location location: write.Add(location); break;
            case Difficulty difficulty: write.Add(difficulty); break;
            case Genre genre: write.Add(genre); break;
            case Quest quest: write.Add(quest); break;
            case Session session: write.Add(session); break;
        }
    }

    private static Versioned<T> Version<T>(CatalogEntity item) where T : class => new(item.Id, item.Version, Map<T>(item));
    private static SeekKey Key(CatalogEntity item) => new(item.Id, (item as Session)?.StartsAt);

    private static T Map<T>(CatalogEntity item) where T : class => (T)(object)(item switch
    {
        Location x => (object)new LocationModel(x.Id, x.Name, x.City, x.Address, x.Metro, x.MapUrl, x.ContactPhone),
        Difficulty x => new DifficultyModel(x.Id, x.Name),
        Genre x => new GenreModel(x.Id, x.Name),
        Quest x => new QuestModel(x.Id, x.LocationId, x.DifficultyId, x.Title, x.Description, x.DurationMinutes,
            x.MinPlayers, x.MaxPlayers, x.MinAge, x.HasActors, x.IsActive, x.Genres.Select(g => g.GenreId).Order().ToArray()),
        Session x => new SessionModel(x.Id, x.QuestId, x.StartsAt, x.PriceKopecks, x.IsOpen),
        _ => throw new ArgumentOutOfRangeException(nameof(item))
    });

    private static void EnsureAdmin(Caller caller)
    {
        if (!caller.IsAdmin)
            throw new ScenarioException("forbidden");
    }

    private static ScenarioException Missing() => new("not_found");

    private static Exception Translate(StorageConflictException error) => error switch
    {
        { Kind: StorageConflict.Unique, Constraint: Persistence.SessionsUniqueStart } =>
            new ScenarioException("session_start_conflict"),
        { Kind: StorageConflict.Unique, Constraint: "genres_name_key" or "difficulties_name_key" } =>
            new ScenarioException("name_conflict"),
        { Kind: StorageConflict.ForeignKey } => Missing(),
        _ => error
    };
}
