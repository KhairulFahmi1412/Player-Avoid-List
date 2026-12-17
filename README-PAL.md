# Player Avoid List (PAL)

Player Avoid List (PAL) is an ASP.NET Core MVC application for managing
and viewing player-avoidance information. **PAL relies on the separate
SSO project for sign-in and authentication.** It is not intended to
provide its own independent user sign-in system.

The repository for SSO can be found here: https://github.com/KhairulFahmi1412/SSO

Note: During development, running PAL locally requires that the SSO project is also running locally in another VS Instance and reachable for sign-in to work.

## Technologies

-   **.NET 8 / ASP.NET Core MVC** --- application framework and web
    interface.
-   **ASP.NET Core authentication and authorization** --- protects pages
    and handles the authenticated user session.
-   **OpenID Connect** --- connects PAL to the SSO identity provider for
    sign-in.
-   **PostgreSQL** --- stores PAL application data.
-   **Entity Framework Core** --- database access and schema migrations.
-   **Docker / Docker Compose** --- containerized deployment of PAL and
    its database.
-   **Cloudflare Tunnel** --- publishes the application through its
    public domain.

## Sign-in dependency: SSO

PAL uses the separate **SSO** application as its OpenID Connect identity
provider.

When a user accesses a page that requires authentication:

1.  PAL checks whether the user has an authenticated session.
2.  If the user is not signed in, PAL redirects them to SSO.
3.  The user signs in through SSO.
4.  SSO redirects the user back to PAL's registered callback URL.
5.  PAL completes the OpenID Connect sign-in and establishes its local
    application session.

Because of this dependency, **SSO must be running and reachable for PAL
sign-in to work**. Deploying PAL by itself does not provide a working
sign-in experience.

The SSO project must also have PAL registered as an OpenID Connect
client, with matching client credentials and an exact redirect URI.

## Configuration

Configure PAL using its local configuration files and environment
variables. Never commit real credentials or secrets to source control.

The production deployment uses settings including:

-   PostgreSQL connection details for the PAL database.
-   The PAL OpenID Connect client secret, matching the client
    registration in SSO.
-   The SSO issuer / authority and the appropriate callback
    configuration, as defined by the application.

For production, the registered callback URL must use the public HTTPS
address, for example:

``` text
https://pal.example.com/signin-oidc
```

Replace the example with the actual PAL domain and ensure it matches the
redirect URI registered in SSO exactly.

## Running locally

1.  Install the **.NET 8 SDK** and ensure PostgreSQL is available.

2.  Start the SSO project and confirm that its OpenID Connect discovery
    document is reachable.

3.  Configure PAL's database connection and OpenID Connect client
    settings.

4.  Ensure PAL's client ID, client secret, issuer, and redirect URI
    match the SSO client registration.

5.  Run PAL:

    ``` bash
    dotnet run
    ```

6.  Open PAL using the local URL printed by ASP.NET Core. When prompted,
    sign in through SSO.

Use the project's launch settings and configuration as the source of
truth for local ports and required settings.

## Running with Docker Compose

PAL's Docker Compose deployment runs the PAL web application and its
PostgreSQL database. Configure the required environment variables before
starting the stack:

``` bash
docker compose up -d --build
```

To rebuild and recreate only the web application after changing its code
or configuration:

``` bash
docker compose up -d --build --force-recreate web
```

To view application logs:

``` bash
docker logs pal-web --tail 100
```

The actual container names, ports, volumes, and networks are defined in
`docker-compose.yml`.

## Deployment notes

-   Deploy SSO as well as PAL, and make sure both public domains are
    reachable.
-   Configure PAL's OpenID Connect client registration in SSO before
    testing sign-in.
-   Use the public HTTPS PAL callback URL in the SSO client's allowed
    redirect URIs.
-   When PAL runs behind Cloudflare Tunnel or another reverse proxy,
    configure and apply ASP.NET Core forwarded headers so PAL recognizes
    the original HTTPS scheme and host. This prevents PAL from
    generating an incorrect HTTP callback URL.
-   Keep PAL's database separate from SSO's database unless the
    architecture is deliberately changed.
-   Persist PostgreSQL data using Docker volumes and keep `.env` files
    and client secrets out of source control.

## Related project

PAL's authentication depends on the **SSO** project. Deploy and
configure SSO first, then register PAL as a client before relying on
PAL's sign-in flow.
