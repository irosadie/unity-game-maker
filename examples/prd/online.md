# Online feature design

A general version of one that was built and works. Its code: `../road/Domain/Online/`, `../road/Data/Online/`, `../road/Platform/`. Server addresses and IDs there are samples, not real ones.

**Ground rule:** every core feature works without internet and without signing in. Without the configuration file, the build still succeeds and the online buttons disappear.

| Feature | In the game | On the server |
|---|---|---|
| Player sessions | automatic, for guests too | players online, session history |
| Announcements | News menu | write and send announcements |
| Sign-in (optional) | from the Leaderboard page | accounts |
| Leaderboard per level | Leaderboard page | time board, cheaters can be removed |
| Account deletion | required when there is sign-in | delete the account's data |

## Structure

- Screens only know `IOnlineService`. There is an empty version for no configuration and a real one.
- `IHttpTransport` and `IOnlineIdentity` are separate so the flow can be tested without a network.
- Every request carries proof that its sender is the genuine app (App Check / Play Integrity) and a random installation key.

## Easy to overlook

- Development and release apps use different IDs, and **both** are registered on the server.
- An emulator does not pass Play Integrity: use the debug provider only in development builds, and register its token. The token changes after a reinstall.
- There are three fingerprints (SHA) to register: the debug key, the release key, and **Play App Signing** after the first upload. Forgetting the last one = sign-in fails only in the app from the Play Store.
- The level list lives in the game and on the server; new levels are added in both.
- Times are sent by the player's phone, so the server can only refuse what is impossible for the route's length. Provide a way to remove cheaters.
- Configuration files, keys and `.env` do not go into git and are not copied to other projects.

## Data sent

Write the list before release and match it with the privacy policy and the data safety form: for all players (random installation ID, open and close times, version, network status, push address when allowed), for signed-in players (name, email, photo), and what other players see (only the name they typed themselves).
