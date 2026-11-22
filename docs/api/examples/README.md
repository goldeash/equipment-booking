# Examples

| File | Content |
|---|---|
| [booking-workflow.http](booking-workflow.http) | The workflow of the [tutorial](../tutorials/book-equipment.md) as HTTP requests: sign in as each role, search, request, see the overlap and validation errors, approve, issue, return, item history and decision log |

## Run the requests

1. Start the API with the demo data ([getting started](../guides/getting-started.md)).
2. Set the environment variable `EB_DEMO_PASSWORD` to the password of the demo accounts and start Visual Studio 2022 17.12 or later (including Visual Studio 2026) from the same environment. If the API runs on another address, change `@host` at the top of the file.
3. Open `booking-workflow.http` and send the requests from top to bottom. The file reads tokens and identifiers from earlier responses (`{{employeeSession.response.body.$.accessToken}}`), so each request depends on the ones above it.

The dates are computed from the current day (`{{$datetime "yyyy-MM-dd"}}`), so the item can be issued on the same day.

The file also works with the REST Client extension of VS Code, which formats dates with Day.js patterns: replace `"yyyy-MM-dd"` with `"YYYY-MM-DD"` in the variables `@start` and `@end`.

## Other ways to try the API

- **Interactive reference:** http://localhost:5186/docs. Send `POST /api/v1/auth/sessions`, copy `accessToken` into the bearer authentication field and call any endpoint from the browser.
- **curl:** every step of the [tutorial](../tutorials/book-equipment.md) is a curl command.
- **Specification based tools:** import [../schemas/openapi.json](../schemas/openapi.json) into Postman, Insomnia or any OpenAPI client generator.
