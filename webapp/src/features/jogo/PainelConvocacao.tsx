import { Check } from "lucide-react";
import { type ReactNode, useState } from "react";
import { Link } from "react-router";
import { Avatar } from "@/components/Avatar";
import { Dialog } from "@/components/Dialog";
import { TipoAtividadeIcone, tipoAtividadeLabels } from "@/features/atividades";
import { useSessao } from "@/features/autenticacao";
import { getErrorMessage } from "@/services/api";
import { AlbumPoses } from "./AlbumPoses";
import { primeiroNome } from "./textosCartas";
import {
  type Convocacao,
  useConvocacoes,
  useResponderConvocacao,
} from "./useConvocacoes";

/** "5 dias restantes", "3 h restantes" ou "menos de 1 h". */
function getTempoRestante(expiraEm: string, agora = Date.now()): string {
  const ms = new Date(expiraEm).getTime() - agora;
  const horas = Math.floor(ms / 3_600_000);
  if (horas >= 24) {
    // Arredondado: logo depois de convocar, são "7 dias", não "6".
    const dias = Math.round(horas / 24);
    return dias === 1 ? "1 dia restante" : `${dias} dias restantes`;
  }
  return horas >= 1 ? `${horas} h restantes` : "menos de 1 h";
}

/** O texto da situação da Convocação, sem expor quem recusou. */
export function getResumoConvocacao(c: Convocacao): string {
  if (c.situacao === "Ativa") return getTempoRestante(c.expiraEm);
  if (c.situacao === "AguardandoVerificacao") return "Esperando verificações";
  return "Encerrada";
}

/**
 * A frase da carta: "Essa semana todo mundo vai de Ciclismo!" ou "Imita a pose da Ana em todo dia de treino!". Quem
 * convocou o IMITA EU! refaz a própria pose.
 */
export const fraseConvocacao = (c: Convocacao, usuarioId?: string) =>
  c.tipoAtividade
    ? `Essa semana todo mundo vai de ${tipoAtividadeLabels[c.tipoAtividade]}!`
    : c.anfitriaoId === usuarioId
      ? "Faz a sua pose de novo em todo dia de treino!"
      : `Imita a pose de ${primeiroNome(c.anfitriaoNome)} em todo dia de treino!`;

/** O que a carta pede, em poucas palavras: "um treino de Ciclismo". */
const objetivoConvocacao = (c: Convocacao) =>
  c.tipoAtividade
    ? `um treino de ${tipoAtividadeLabels[c.tipoAtividade]}`
    : "a pose em todo dia de treino";

/**
 * O símbolo da Convocação: o tipo de treino do TODO MUNDO, ou a pose do IMITA EU!, que abre grande ao tocar.
 * O pequeno, da lista, é só imagem: ali a linha inteira já é um link.
 */
export function IconeConvocacao({
  convocacao: c,
  tamanho = "md",
}: {
  convocacao: Convocacao;
  tamanho?: "sm" | "md";
}) {
  const [aberta, setAberta] = useState(false);
  const caixa = tamanho === "sm" ? "size-8" : "size-12";
  if (!c.referenciaUrl)
    return (
      <span
        className={`grid ${caixa} shrink-0 place-items-center rounded-lg border-2 border-outline bg-reward text-on-reward`}
      >
        {c.tipoAtividade && (
          <TipoAtividadeIcone
            tipo={c.tipoAtividade}
            className={tamanho === "sm" ? "size-5" : "size-7"}
          />
        )}
      </span>
    );

  const miniatura = (
    <img
      src={`${c.referenciaUrl}/miniatura`}
      alt=""
      loading="lazy"
      className="aspect-[3/4] w-full object-cover"
    />
  );
  if (tamanho === "sm")
    return (
      <span className="w-8 shrink-0 overflow-hidden rounded-lg border-2 border-outline bg-reward">
        {miniatura}
      </span>
    );

  return (
    <>
      <button
        type="button"
        onClick={() => setAberta(true)}
        aria-label={`Ver a pose de ${primeiroNome(c.anfitriaoNome)}`}
        className="w-12 shrink-0 overflow-hidden rounded-lg border-2 border-outline bg-reward tap"
      >
        {miniatura}
      </button>
      <Dialog
        open={aberta}
        title={`A pose de ${primeiroNome(c.anfitriaoNome)}`}
        onClose={() => setAberta(false)}
      >
        {aberta && (
          <img
            src={c.referenciaUrl}
            alt={`A pose de ${primeiroNome(c.anfitriaoNome)}`}
            className="w-full rounded-xl border-2 border-outline"
          />
        )}
      </Dialog>
    </>
  );
}

/** Os rostos da galera, com um ✓ em quem concluiu. */
function RostosConvocacao({ convocacao }: { convocacao: Convocacao }) {
  return (
    <ul className="flex flex-wrap gap-1.5">
      {convocacao.participantes.map((p) => (
        <li key={p.usuarioId} className="relative flex">
          <Avatar nome={p.nomeExibicao} id={p.usuarioId} size={32} />
          <span className="sr-only">
            {p.nomeExibicao}
            {p.situacao === "Concluida" ? ": concluiu" : ""}
          </span>
          {p.situacao === "Concluida" && (
            <span
              aria-hidden="true"
              className="absolute -right-1 -bottom-1 grid size-4 place-items-center rounded-full bg-success text-surface"
            >
              <Check className="size-3" strokeWidth={3} />
            </span>
          )}
        </li>
      ))}
    </ul>
  );
}

/**
 * O painel da Convocação na praça, acima da Mão (decisão 0091): a ativa, ou a última com votação da melhor pose,
 * com o convite que não trava o app ("Tô dentro!" / "Dessa vez não"). As outras ficam na página do grupo.
 */
export function PainelConvocacao({ grupoId }: { grupoId: string }) {
  const convocacoes = useConvocacoes(grupoId);
  const destaque = convocacoes.data?.destaque;
  if (!destaque) return null;
  return <Painel grupoId={grupoId} convocacao={destaque} />;
}

function Painel({
  grupoId,
  convocacao: c,
}: {
  grupoId: string;
  convocacao: Convocacao;
}) {
  const usuarioId = useSessao().data?.id;
  return (
    <section
      aria-labelledby="convocacao-titulo"
      className="card mt-2 border-2 border-outline p-3"
    >
      <div className="flex items-start gap-3">
        <IconeConvocacao convocacao={c} />
        <div className="min-w-0 flex-1">
          <p className="flex items-center gap-2">
            <span className="chip bg-reward px-1 text-2xs text-on-reward uppercase">
              Global
            </span>
            <span className="text-xs text-muted">{getResumoConvocacao(c)}</span>
          </p>
          <h2
            id="convocacao-titulo"
            className="mt-1 text-lg leading-tight uppercase"
          >
            {c.nome}
          </h2>
          <p className="text-sm">{fraseConvocacao(c, usuarioId)}</p>
          <p className="text-xs text-muted">
            Lançado por {primeiroNome(c.anfitriaoNome)} · {c.concluidas} de{" "}
            {c.participantes.length} concluíram
          </p>
        </div>
      </div>
      <div className="mt-3 flex items-center justify-between gap-3">
        <RostosConvocacao convocacao={c} />
        <Link
          to={`/grupos/${grupoId}/convocacoes/${c.id}`}
          className="alvo-toque shrink-0 text-xs font-semibold text-link tap"
        >
          Detalhes
        </Link>
      </div>
      {c.album && c.situacao === "Encerrada" && (
        <AlbumPoses grupoId={grupoId} convocacao={c} compacto />
      )}
      <MinhaParte grupoId={grupoId} convocacao={c} />
    </section>
  );
}

/** O que cabe a quem vê: responder, sair, ou o resultado. */
export function MinhaParte({
  grupoId,
  convocacao: c,
}: {
  grupoId: string;
  convocacao: Convocacao;
}) {
  const responder = useResponderConvocacao(grupoId, c.id);
  const [confirmarSaida, setConfirmarSaida] = useState(false);
  const anfitriao = c.devolucao !== null;
  const objetivo = objetivoConvocacao(c);
  const pose = c.codigo === "ImitaEu";

  let conteudo: ReactNode = null;
  switch (c.minhaSituacao) {
    case "Pendente":
      conteudo = (
        <>
          <p className="text-xs text-muted">
            {pose
              ? "Depois de um treino, tire a foto imitando a pose: aprovada pela galera, rende +30 EN."
              : `Um treino verificado de ${tipoAtividadeLabels[c.tipoAtividade ?? "Outro"]} até o prazo rende +30 EN.`}{" "}
            Sem resposta até lá, FADIGA.
          </p>
          <div className="mt-2 flex gap-2">
            <button
              type="button"
              className="btn-primary h-11 flex-1"
              disabled={responder.isPending}
              onClick={() => responder.mutate("Aceita")}
            >
              Tô dentro!
            </button>
            <button
              type="button"
              className="btn-ghost h-11 flex-1 text-xs"
              disabled={responder.isPending}
              onClick={() => responder.mutate("Recusada")}
            >
              Dessa vez não · FADIGA
            </button>
          </div>
        </>
      );
      break;
    case "Participando":
      conteudo = confirmarSaida ? (
        <>
          <p className="text-xs">Sair conta como não cumprida: dá FADIGA.</p>
          <div className="mt-2 flex gap-2">
            <button
              type="button"
              className="btn-danger h-11 flex-1"
              disabled={responder.isPending}
              onClick={() => responder.mutate("Desistiu")}
            >
              Sair · FADIGA
            </button>
            <button
              type="button"
              className="btn-ghost h-11 flex-1"
              onClick={() => setConfirmarSaida(false)}
            >
              Ficar
            </button>
          </div>
        </>
      ) : (
        <div className="flex items-center justify-between gap-2">
          <p className="text-xs">
            {anfitriao ? "Você convocou: vale pra você também. " : ""}
            {pose
              ? "Todo dia de treino precisa da pose, até 30 min depois de um treino. Aprovadas, +30 EN no fim."
              : `Faça ${objetivo}.`}{" "}
            Recompensa: <strong>+30 EN</strong>
          </p>
          {c.podeSair && (
            <button
              type="button"
              className="btn-ghost h-11 shrink-0 px-3 text-xs"
              onClick={() => setConfirmarSaida(true)}
            >
              Sair
            </button>
          )}
        </div>
      );
      break;
    case "AguardandoVerificacao":
      conteudo = (
        <p className="text-xs">
          {pose
            ? "Pose enviada! A galera avalia o treino e a pose."
            : "Treino registrado! Aguardando verificação."}
        </p>
      );
      break;
    case "Concluida":
      conteudo = (
        <p className="font-semibold text-success">
          Missão cumprida! +{c.minhaRecompensa} EN
        </p>
      );
      break;
    case "Recusada":
    case "Desistiu":
    case "Falhou":
    case "Expirada":
      conteudo = <p className="text-xs text-muted">Dessa vez não rolou.</p>;
      break;
  }

  return (
    <div className="mt-3 border-t border-border pt-3" aria-live="polite">
      {conteudo}
      {anfitriao && (
        <p className="mt-1 text-xs text-muted">
          {c.devolucao
            ? `Já voltaram +${c.devolucao} EN da carta (+${c.devolucaoPorPessoa} EN por quem cumpre ou recusa, metade por quem não cumpre).`
            : `Cada pessoa da galera devolve +${c.devolucaoPorPessoa} EN da carta se cumprir ou recusar, e +${Math.floor((c.devolucaoPorPessoa ?? 0) / 2)} EN se não cumprir.`}
        </p>
      )}
      {responder.isError && (
        <p role="alert" className="form-error mt-2">
          {getErrorMessage(responder.error)}
        </p>
      )}
    </div>
  );
}
