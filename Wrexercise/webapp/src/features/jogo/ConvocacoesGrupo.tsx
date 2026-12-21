import { ChevronRight } from "lucide-react";
import { Link } from "react-router";
import { SectionTitle } from "@/components/PageHeader";
import { tipoAtividadeLabels } from "@/features/atividades";
import { getErrorMessage } from "@/services/api";
import { IconeConvocacao, getResumoConvocacao } from "./PainelConvocacao";
import { primeiroNome } from "./textosCartas";
import { type Convocacao, useConvocacoes } from "./useConvocacoes";

const formatarDia = (instante: string) =>
  new Date(instante).toLocaleDateString("pt-BR", {
    day: "numeric",
    month: "short",
  });

/** O que ainda está em aberto na Convocação, ou `null`: a encerrada fica sem selo, as datas já dizem. */
function getSelo(c: Convocacao): string | null {
  if (c.votacao?.aberta) return "Votação aberta";
  return c.situacao === "Encerrada" ? null : getResumoConvocacao(c);
}

/** As Convocações em linhas, cada uma com o link para o detalhe. */
export function ListaConvocacoes({
  grupoId,
  convocacoes,
}: {
  grupoId: string;
  convocacoes: Convocacao[];
}) {
  return (
    <ul className="card divide-y divide-border overflow-hidden">
      {convocacoes.map((c) => (
        <li key={c.id}>
          <Link
            to={`/grupos/${grupoId}/convocacoes/${c.id}`}
            className="flex items-center gap-3 p-4 transition-colors hover:bg-surface-muted"
          >
            <IconeConvocacao convocacao={c} tamanho="sm" />
            <div className="min-w-0 flex-1">
              <p className="truncate text-sm font-semibold">
                {c.nome}
                {c.tipoAtividade &&
                  ` · ${tipoAtividadeLabels[c.tipoAtividade]}`}
              </p>
              <p className="text-xs text-muted">
                Por {primeiroNome(c.anfitriaoNome)} · {formatarDia(c.criadaEm)}{" "}
                a {formatarDia(c.expiraEm)} · {c.concluidas} de{" "}
                {c.participantes.length} concluíram
              </p>
              {getSelo(c) && <span className="chip mt-1.5">{getSelo(c)}</span>}
            </div>
            <ChevronRight
              aria-hidden="true"
              className="size-4 shrink-0 text-muted"
            />
          </Link>
        </li>
      ))}
    </ul>
  );
}

/**
 * As Convocações do grupo, na página dele (decisão 0091): a ativa e as que já saíram da praça. Some enquanto o
 * grupo não tem nenhuma.
 */
export function ConvocacoesGrupo({ grupoId }: { grupoId: string }) {
  const convocacoes = useConvocacoes(grupoId);
  const recentes = convocacoes.data?.recentes ?? [];
  if (!convocacoes.isError && recentes.length === 0) return null;

  return (
    <section>
      <SectionTitle>Convocações</SectionTitle>
      {convocacoes.isError ? (
        <p role="alert" className="form-error">
          {getErrorMessage(convocacoes.error)}
        </p>
      ) : (
        <ListaConvocacoes grupoId={grupoId} convocacoes={recentes} />
      )}
    </section>
  );
}
