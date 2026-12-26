import { Check, ChevronDown, Plus } from "lucide-react";
import { useState } from "react";
import { Link, useMatch, useNavigate } from "react-router";
import { Dialog } from "@/components/Dialog";
import { useGrupos, usePrepararGrupo } from "@/features/grupos";
import { sairDaPraca, usePrepararCena } from "@/features/jogo";
import { usePrepararResumo } from "@/features/progresso";

/**
 * A troca de grupo: uma pílula com o nome do grupo atual, só nas abas que são de um grupo (Início,
 * Atividades e Grupo) e só para quem tem mais de um. Tocar abre a folha com os grupos.
 */
export function SeletorDeGrupo({ grupoId }: { grupoId: string }) {
  const grupos = useGrupos();
  const navigate = useNavigate();
  const prepararCena = usePrepararCena();
  const prepararGrupo = usePrepararGrupo();
  const prepararResumo = usePrepararResumo();
  const [aberto, setAberto] = useState(false);
  const noInicio = useMatch("/grupos/:id/inicio");
  const emAtividades = useMatch("/grupos/:id/atividades");
  const noGrupo = useMatch("/grupos/:id");
  const naAba =
    !!noInicio || !!emAtividades || (!!noGrupo && noGrupo.params.id !== "novo");

  const atual = grupos.data?.find(({ id }) => id === grupoId);
  if (!naAba || !grupos.data || grupos.data.length < 2 || !atual) return null;

  // A troca fica na mesma aba: do Início de um grupo para o Início do outro.
  const destino = (id: string) =>
    emAtividades
      ? `/grupos/${id}/atividades`
      : noGrupo
        ? `/grupos/${id}`
        : `/grupos/${id}/inicio`;

  return (
    <>
      <button
        type="button"
        aria-haspopup="dialog"
        className="alvo-toque mb-3 flex h-8 max-w-full items-center gap-1.5 rounded-full border border-border bg-surface pr-2 pl-3 text-sm font-semibold tap"
        onClick={() => setAberto(true)}
      >
        <span className="sr-only">Trocar de grupo. Grupo atual: </span>
        <span className="truncate">{atual.nome}</span>
        <ChevronDown
          aria-hidden="true"
          className="size-4 shrink-0 text-muted"
        />
      </button>
      <Dialog
        folha
        open={aberto}
        title="Seus grupos"
        onClose={() => setAberto(false)}
      >
        <ul className="-mx-2">
          {grupos.data.map(({ id, nome, totalMembros }) => (
            <li key={id}>
              <button
                type="button"
                aria-current={id === grupoId ? "true" : undefined}
                className="flex min-h-14 w-full items-center gap-3 rounded-lg px-2 py-2 text-left tap hover:bg-surface-muted"
                onClick={() => {
                  setAberto(false);
                  if (id === grupoId) return;
                  // Na praça, os colegas saem antes, e os do outro grupo entram (useEntrada).
                  void sairDaPraca(() =>
                    Promise.all([
                      prepararGrupo(id),
                      prepararResumo(id),
                      prepararCena(id),
                    ]),
                  ).then(() =>
                    navigate(destino(id), { state: { trocaDeGrupo: true } }),
                  );
                }}
              >
                <span
                  aria-hidden="true"
                  className={`grid size-10 shrink-0 place-items-center rounded-lg border-2 border-outline font-display text-base ${id === grupoId ? "bg-reward text-on-reward" : "bg-surface-muted text-muted"}`}
                >
                  {nome.trim().charAt(0).toUpperCase()}
                </span>
                <span className="min-w-0 flex-1">
                  <span className="block truncate text-sm font-semibold">
                    {nome}
                  </span>
                  <span className="block text-xs text-muted">
                    {totalMembros} {totalMembros === 1 ? "membro" : "membros"}
                  </span>
                </span>
                {id === grupoId && (
                  <Check
                    aria-hidden="true"
                    className="size-5 shrink-0 text-link"
                  />
                )}
              </button>
            </li>
          ))}
        </ul>
        <Link
          to="/grupos/novo"
          className="btn-secondary mt-3 w-full"
          onClick={() => setAberto(false)}
        >
          <Plus aria-hidden="true" className="size-5" />
          Criar grupo
        </Link>
      </Dialog>
    </>
  );
}
