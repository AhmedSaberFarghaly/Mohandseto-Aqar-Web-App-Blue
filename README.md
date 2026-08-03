# Mohandseto-Aqar-Web-App-Blue

## Shared mobile/web accounts

The website uses the same Firebase Authentication project and the same
`user/{uid}` Firestore profiles as the mobile application. ASP.NET Identity is
kept only for the website cookie and website-specific local relationships.

Configure these values with .NET user-secrets for local development:

```powershell
dotnet user-secrets set "Firebase:ApiKey" "<Firebase web API key>"
dotnet user-secrets set "Firebase:ProjectId" "<Firebase project id>"
```

For deployment, set `Firebase__ApiKey` and `Firebase__ProjectId` in the hosting
environment. Do not deploy with empty values: registration deliberately fails
closed so the website cannot create an account that is unavailable in the
mobile application.
Mohandseto-Aqar-Web-App-Blue
