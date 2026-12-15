import { RefreshCw } from "lucide-react";

/**
 * A tela de quando uma página quebra ou não carrega (por exemplo, o pedaço dela não chega porque o
 * app foi atualizado ou a rede caiu). Sem ela, o roteador mostra a tela padrão dele, em inglês e sem
 * saída. Recarregar busca a versão nova; "Ir para o início" serve quando só aquela página falha.
 */
export function TelaDeErro() {
  return (
    <main className="mx-auto flex min-h-dvh max-w-md flex-col justify-center px-6 py-10 text-center">
      <h1 className="font-display text-3xl leading-tight uppercase">
        Ops, deu ruim aqui
      </h1>
      <p role="alert" className="mt-2 text-sm text-muted">
        Essa tela não abriu. Pode ser a conexão ou uma atualização do app. Seus
        treinos estão a salvo.
      </p>
      <button
        type="button"
        className="btn-primary mt-6 h-12 w-full"
        onClick={() => window.location.reload()}
      >
        <RefreshCw aria-hidden="true" className="size-4" />
        Tentar de novo
      </button>
      <a href="/" className="btn-secondary mt-3 h-12 w-full">
        Ir para o início
      </a>
    </main>
  );
}
