# Absence Resource Planning Client

The React and TypeScript client for the Business Esbjerg holiday planning API.

## Run locally

Start the API on `http://localhost:5091`, then from this directory run:

```sh
bun install --frozen-lockfile
bun run dev
```

The development client runs on `http://localhost:5173`.

## Employee access

Accounting creates an employee and their login together from the Employees
page. Set a username and an initial password of at least 12 characters, then
provide those credentials to the employee securely. Passwords are hashed by
the API and are not returned to the client.

## Checks

```sh
bun run build
bun run lint
```

The Playwright end-to-end tests additionally require the API and test data to
be running; the repository CI workflow prepares both.
