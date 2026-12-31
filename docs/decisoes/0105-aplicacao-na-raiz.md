# 0105 — Aplicação na raiz do repositório

**Status:** DECIDIDA. Altera a `0004-estrutura-do-repositorio.md`: a pasta `Wrexercise/` deixa de existir.

## Contexto

A aplicação ficava em `Wrexercise/`, dentro de um repositório também chamado `Wrexercise`. A pasta com o nome repetido parecia uma cópia do repositório ou um worktree esquecido, e acrescentava um nível a todo caminho da aplicação.

## Alternativas consideradas

- **Manter `Wrexercise/`:** nada muda, mas a confusão continua.
- **Renomear a pasta (por exemplo, `app/`):** tira a repetição do nome, mas mantém o nível extra.
- **Aplicação na raiz:** `Program.cs`, `Wrexercise.csproj`, `Features/`, `Infrastructure/` e `webapp/` ficam direto na raiz.

## Decisão

```text
Program.cs  Wrexercise.csproj  appsettings*.json  Properties/
Features/
Infrastructure/
webapp/                     # código-fonte do frontend
wwwroot/                    # gerado a partir de webapp/, fora do git
Wrexercise.UnitTests/
Wrexercise.IntegrationTests/
deploy/  scripts/  docs/  pixel-art/
```

As regras do backend, antes em `Wrexercise/AGENTS.md`, ficam em `Features/AGENTS.md`.

## Impacto

- `Wrexercise.csproj` passa a enxergar o repositório inteiro. Ele exclui dos itens padrão `webapp/`, os dois projetos de teste, `pixel-art/`, `docs/`, `deploy/`, `scripts/`, `specs/`, `TestResults/`, `global.json` e `nuget.config`. Uma pasta nova na raiz que não seja da aplicação entra nessa lista; sem isso, os `.cs` e `.json` dela entram no build e na publicação.
- `deploy/Dockerfile` copia só os arquivos e as pastas da aplicação, um a um, em vez da pasta `Wrexercise/`.
- Os comandos `npm` rodam em `webapp/`.
- Mudam os caminhos em `Wrexercise.slnx`, nos projetos de teste, em `scripts/verify.sh`, `scripts/gerar-icones.sh`, `run.bat`, `.gitignore`, `.dockerignore` e nos scripts de `pixel-art/`.
- Nada muda no que é implantado: o binário, o `wwwroot/` e os caminhos no celular e no Docker são os mesmos. As decisões antigas continuam citando `Wrexercise/...`: leia esses caminhos sem o prefixo.
