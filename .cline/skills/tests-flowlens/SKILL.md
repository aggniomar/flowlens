---
name: tests-flowlens
description: Écrire et lancer les tests de FlowLens (xUnit + FluentAssertions pour le backend avec l'API en mémoire, Vitest + Testing Library pour le frontend), et lire leurs erreurs. À utiliser pour toute case qui demande des tests ou quand un test échoue.
---

# Tests FlowLens

## Backend : tests d'intégration (`backend/tests/FlowLens.IntegrationTests`)
- L'API tourne en mémoire : `FlowLensApiFactory` (base EF InMemory, e-mails capturés dans `factory.Emails`). **Aucune base PostgreSQL n'est nécessaire.**
- Toute classe de test : `[Collection(ApiTestGroup.Name)]` et constructeur `(FlowLensApiFactory factory)`. Ne crée pas d'autre `WebApplicationFactory` (le logger Serilog ne peut être initialisé qu'une fois).
- Client : `factory.CreateHttpsClient()`. Données uniques : `TestData.NewEmail()`, `TestData.Registration(email)`.
- Pour un endpoint `[Authorize]`, il faut un utilisateur connecté. Crée une fois `Infrastructure/TestAuth.cs` (en copiant `RegisterAndConfirmAsync` de `Auth/AuthEndpointsTests.cs`) :
  ```csharp
  public static async Task<HttpClient> CreateLoggedInClientAsync(FlowLensApiFactory factory)
  {
      var client = factory.CreateHttpsClient();
      var email = TestData.NewEmail();
      (await client.PostAsJsonAsync("/api/v1/auth/register", TestData.Registration(email))).EnsureSuccessStatusCode();
      var (userId, token) = factory.Emails.LastLinkFor(email);
      (await client.PostAsJsonAsync("/api/v1/auth/confirm-email", new ConfirmEmailRequest(userId, token))).EnsureSuccessStatusCode();
      var login = await client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequest(email, TestData.Password));
      var body = await login.Content.ReadFromJsonAsync<AuthResponse>();
      client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", body!.AccessToken);
      return client;
  }
  ```
- Un test = un comportement : `Create_WithDuplicateName_Returns409`. Structure Arrange / Act / Assert séparée par des lignes vides.
- Erreurs de validation : lire `errors` du Problem Details (voir `ReadErrorsAsync` dans `AuthEndpointsTests.cs`) ; les clés sont en camelCase (`name`, `company.city`).

## Backend : tests unitaires (`backend/tests/FlowLens.UnitTests`)
- Validateurs : instancier le validateur et vérifier `Errors.Should().Contain(e => e.PropertyName == "Name")`.

## Lancer
- `cd backend` puis `dotnet test` (tout) ou `dotnet test --filter "FullyQualifiedName~Projects"` (un groupe).
- Lire la sortie : le nom du test en échec, `Expected ... but found ...`, puis la pile. Corrige le **code** si le test décrit l'exigence ; ne modifie un test existant que s'il est faux, et dis-le.

## Frontend (`frontend/`)
- `npm.cmd run test` (Vitest). Modèle : `src/features/auth/RegisterPage.test.tsx`.
- Page avec TanStack Query :
  ```tsx
  render(
    <QueryClientProvider client={new QueryClient({ defaultOptions: { queries: { retry: false } } })}>
      <MemoryRouter><ProjectsPage /></MemoryRouter>
    </QueryClientProvider>,
  )
  ```
- Si la page utilise `useAuth`, entoure-la d'un `AuthContext.Provider` avec une valeur de test (`status: 'authenticated'`, un `user`), ou simule `fetch`.
