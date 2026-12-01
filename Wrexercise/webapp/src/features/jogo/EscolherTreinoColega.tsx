import { useState } from "react";
import { Dialog } from "@/components/Dialog";
import type { TipoAtividade } from "@/features/atividades";
import { EscolherTipo } from "./EscolherTipo";
import { getPrevia } from "./textosCartas";
import type { CartaMao, PreviaJogada } from "./useCartas";

/**
 * Antes do arremesso da VOCÊ VAI DE… (decisão 0093), sozinha ou numa Fusão: quem joga escolhe o
 * tipo do próximo treino do colega. Os tipos vêm do servidor, na Loja.
 */
export function EscolherTreinoColega({
  nome,
  envio,
  tipos,
  previa,
  onArremessar,
  onClose,
}: {
  nome: string;
  envio: { carta: CartaMao; fusao?: CartaMao } | null;
  tipos: readonly TipoAtividade[];
  previa: PreviaJogada | undefined;
  onArremessar: (tipo: TipoAtividade) => void;
  onClose: () => void;
}) {
  return (
    <Dialog open={envio !== null} title="VOCÊ VAI DE…" onClose={onClose}>
      {envio && (
        <Conteudo
          key={envio.carta.id}
          nome={nome}
          envio={envio}
          tipos={tipos}
          previa={previa}
          onArremessar={onArremessar}
        />
      )}
    </Dialog>
  );
}

function Conteudo({
  nome,
  envio,
  tipos,
  previa,
  onArremessar,
}: {
  nome: string;
  envio: { carta: CartaMao; fusao?: CartaMao };
  tipos: readonly TipoAtividade[];
  previa: PreviaJogada | undefined;
  onArremessar: (tipo: TipoAtividade) => void;
}) {
  const [tipo, setTipo] = useState<TipoAtividade>();
  return (
    <div className="grid gap-4">
      <EscolherTipo
        legenda={`${nome} vai de…`}
        tipos={tipos}
        valor={tipo}
        onChange={setTipo}
      />
      {tipo && previa && (
        <p aria-live="polite" className="text-sm">
          {getPrevia(nome, envio.carta, envio.fusao, previa, tipo)}
        </p>
      )}
      <button
        type="button"
        className="btn-primary h-12 w-full"
        disabled={!tipo}
        onClick={() => tipo && onArremessar(tipo)}
      >
        {!tipo
          ? "Escolha o treino"
          : envio.fusao
            ? "Jogar fusão"
            : "Arremessar"}
      </button>
    </div>
  );
}
