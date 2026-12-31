import {
  ChevronRight,
  Clock,
  CloudOff,
  Flame,
  Plus,
  Target,
} from "lucide-react";
import { Link, useParams } from "react-router";
import { Avatar } from "@/components/Avatar";
import { EmptyState } from "@/components/EmptyState";
import { SectionTitle } from "@/components/PageHeader";
import { ProgressRing } from "@/components/ProgressRing";
import { SplashScreen } from "@/components/SplashScreen";
import { useAtividadesFeed } from "@/features/atividades";
import { useSessao } from "@/features/autenticacao";
import {
  canGerenciarDesafios,
  FaixaSemana,
  formatarMeta,
  formatarTempoAteFim,
  getHojeNoFuso,
  HojeNoDesafio,
  useDesafio,
  useProgresso,
} from "@/features/desafios";
import { AvisoAvaliacao, FeedAtividade } from "@/features/feed";
import { useGrupo } from "@/features/grupos";
import {
  CelebracaoConquista,
  CenaGrupo,
  ChegadaPagina,
  ConviteJogo,
  SaudacaoAlternada,
  useEmChegada,
} from "@/features/jogo";
import { SinoNotificacoes } from "@/features/notificacoes";
import {
  getDisputa,
  getMotivacao,
  LinhaParticipante,
  useResumoGrupo,
  type ResumoGrupo,
} from "@/features/progresso";
import { getErrorMessage } from "@/services/api";

function getSaudacao(agora: Date): string {
  const hora = agora.getHours();
  if (hora < 12) return "Bom dia";
  return hora < 18 ? "Boa tarde" : "Boa noite";
}

function SuaSemana({
  grupoId,
  desafioId,
  usuarioId,
  diasRestantes,
}: {
  grupoId: string;
  desafioId: string;
  usuarioId: string;
  /** Do resumo; sem ele, a semana já acabou ou ainda não começou. */
  diasRestantes: number | undefined;
}) {
  const desafio = useDesafio(desafioId);
  const progresso = useProgresso(desafioId);

  if (progresso.isError || desafio.isError) {
    return (
      <p role="alert" className="form-error">
        {getErrorMessage(progresso.error ?? desafio.error)}
      </p>
    );
  }
  if (!progresso.data || !desafio.data) {
    return (
      <p role="status" className="card p-5 text-sm text-muted">
        Carregando sua semana…
      </p>
    );
  }

  const {
    sessoesPorSemana: meta,
    semanaAtual,
    participantes,
    seusDias,
    seusSegundosPorDia,
  } = progresso.data;
  const eu = participantes.find((p) => p.usuarioId === usuarioId);
  const verificadas = eu?.sessoesVerificadas ?? 0;
  const provisorias = eu?.sessoesProvisorias ?? 0;
  const ordenados = [...participantes].sort(
    (a, b) =>
      b.sessoesVerificadas - a.sessoesVerificadas ||
      b.sessoesProvisorias - a.sessoesProvisorias,
  );
  const motivacao = getMotivacao({
    verificadas,
    provisorias,
    meta,
    diasRestantes: diasRestantes ?? 7,
    contaNestaSemana: eu?.contaNestaSemana ?? true,
  });
  const contando = participantes.filter((p) => p.contaNestaSemana);
  const hoje = getHojeNoFuso(desafio.data.fusoHorario);
  const hojeNaSemana =
    semanaAtual && hoje >= semanaAtual.inicio && hoje <= semanaAtual.fim;
  const bateram = contando.filter((p) => p.metaCumprida).length;

  return (
    <div className="grid gap-5 lg:grid-cols-[1.1fr_1fr]">
      <section className="card-sticker relative overflow-hidden p-5">
        <div
          aria-hidden="true"
          className="pointer-events-none absolute -top-6 -right-6 size-32 halftone"
        />
        <div className="relative flex items-center justify-between gap-2">
          <p className="eyebrow">Sua semana</p>
          <span className="chip chip-soft">{meta} treinos por semana</span>
        </div>
        <div className="relative mt-4 flex items-center gap-5">
          <ProgressRing
            label="Seu progresso nesta semana"
            valor={verificadas}
            provisorio={provisorias}
            max={meta}
          >
            <div>
              <p className="font-display text-4xl leading-none">
                {Math.min(verificadas, meta)}
                <span className="text-xl text-muted">/{meta}</span>
              </p>
              <p className="mt-1 text-2xs text-muted">dias</p>
            </div>
          </ProgressRing>
          <div className="min-w-0 flex-1">
            <p className="font-display text-2xl leading-tight uppercase">
              {motivacao.titulo}
            </p>
            <p className="mt-1 text-sm">{motivacao.detalhe}</p>
            {semanaAtual && (
              <p className="mt-2 flex items-center gap-1.5 text-sm text-muted">
                <Clock aria-hidden="true" className="size-4 shrink-0" />
                Semana fecha em{" "}
                {formatarTempoAteFim(semanaAtual.fim, desafio.data.fusoHorario)}
              </p>
            )}
            <p className="mt-1 text-sm text-muted">
              Mínimo de {formatarMeta(desafio.data)}
            </p>
          </div>
        </div>
        {semanaAtual && (
          <FaixaSemana
            inicio={semanaAtual.inicio}
            dias={seusDias}
            metasPorTipo={desafio.data.metasPorTipo}
            fusoHorario={desafio.data.fusoHorario}
          />
        )}
        {hojeNaSemana && eu?.contaNestaSemana !== false && (
          <HojeNoDesafio
            desafio={desafio.data}
            segundosPorTipo={
              seusSegundosPorDia.find((d) => d.data === hoje)
                ?.segundosPorTipo ?? []
            }
          />
        )}
        {eu && !eu.contaNestaSemana && (
          <p className="mt-3 rounded-lg bg-surface-muted p-3 text-sm text-muted">
            Você entrou no meio desta semana. Seus treinos contam para a meta a
            partir da próxima segunda.
          </p>
        )}
        {provisorias > verificadas && (
          <p className="mt-3 text-xs text-muted">
            {provisorias - verificadas} aguardando verificação
          </p>
        )}
        <Link
          to={`/grupos/${grupoId}/atividades/nova`}
          className="btn-primary mt-5 w-full"
        >
          <Plus aria-hidden="true" className="size-5" />
          Registrar atividade
        </Link>
      </section>

      <section className="card p-4">
        <div className="flex items-center justify-between gap-2 px-2 pb-2">
          <div className="min-w-0">
            <p className="eyebrow">Desafio</p>
            <p className="truncate font-display text-xl uppercase">
              {desafio.data.nome}
            </p>
            <p className="text-xs text-muted">
              {bateram} de {contando.length} já bateram a meta
            </p>
          </div>
          <Link
            to={`/grupos/${grupoId}`}
            className="flex shrink-0 items-center text-sm font-semibold text-link"
          >
            Ver grupo
            <ChevronRight aria-hidden="true" className="size-4" />
          </Link>
        </div>
        {ordenados.map((p) => (
          <LinhaParticipante
            key={p.usuarioId}
            usuarioId={p.usuarioId}
            nomeExibicao={p.nomeExibicao}
            verificadas={p.sessoesVerificadas}
            provisorias={p.sessoesProvisorias}
            meta={meta}
            voce={p.usuarioId === usuarioId}
            contaNestaSemana={p.contaNestaSemana}
            grupoId={grupoId}
          />
        ))}
      </section>
    </div>
  );
}

function InicioJogo({
  grupoId,
  usuarioId,
  resumo,
}: {
  grupoId: string;
  usuarioId: string;
  resumo: ResumoGrupo | undefined;
}) {
  // Com meta, o progresso fica no cabeçalho (anel no avatar e saudação alternada).
  const temMeta = !!(resumo?.meuProgresso && resumo.sessoesPorSemana);
  // Medalhas só com o desafio em curso ou encerrado, e só quando alguém já tem atividade
  // verificada: no começo, com todos zerados, a ordem seria só alfabética.
  const comClassificacao =
    resumo?.desafio &&
    resumo.desafio.situacao !== "Agendado" &&
    resumo.desafio.situacao !== "Cancelado" &&
    resumo.classificacao.some((c) => c.sessoesVerificadas > 0);

  return (
    <div className="mt-6 space-y-4">
      <CenaGrupo
        grupoId={grupoId}
        usuarioId={usuarioId}
        classificacao={comClassificacao ? resumo.classificacao : undefined}
      />
      {!temMeta && resumo && (
        <p className="card p-4 text-sm text-muted">
          {!resumo.desafio
            ? "O grupo está sem desafio no momento."
            : resumo.desafio.situacao === "Agendado"
              ? `O desafio ${resumo.desafio.nome} ainda não começou.`
              : "Sem meta para você nesta semana."}
        </p>
      )}
    </div>
  );
}

/** Os dias seguidos de quem vê, em todos os grupos (ADR 0104): leva ao calendário do Perfil. */
function DiasSeguidosSelo({ dias }: { dias: number }) {
  return (
    <Link
      to="/perfil"
      aria-label={`${dias} ${dias === 1 ? "dia seguido" : "dias seguidos"}: ver o calendário`}
      className="alvo-toque absolute -right-2 -bottom-1 flex items-center gap-0.5 rounded-full border-2 border-outline bg-surface py-0.5 pr-1.5 pl-1 tap"
    >
      <Flame aria-hidden="true" className="size-3.5 text-warning" />
      <span aria-hidden="true" className="font-score text-sm leading-none">
        {dias}
      </span>
    </Link>
  );
}

export function InicioPage() {
  const { id = "" } = useParams();
  const { data: usuario } = useSessao();
  const grupo = useGrupo(id);
  const resumo = useResumoGrupo(id);
  const emChegada = useEmChegada();

  if (grupo.isPending || !usuario) return <SplashScreen />;

  // A Chegada de uma carta vale em qualquer modo, também no App (decisão 0076).
  if (emChegada && !grupo.isError) {
    return <ChegadaPagina grupoId={id} usuarioId={usuario.id} />;
  }

  if (grupo.isError) {
    return (
      <div className="card">
        <EmptyState
          icon={CloudOff}
          title="Não foi possível carregar"
          description={getErrorMessage(grupo.error)}
          action={
            <Link to="/" className="btn-secondary">
              Voltar
            </Link>
          }
        />
      </div>
    );
  }

  const agora = new Date();
  const hoje = new Intl.DateTimeFormat("pt-BR", {
    weekday: "short",
    day: "numeric",
    month: "long",
  })
    .format(agora)
    .replace(".", "");
  const primeiroNome = usuario.nomeExibicao.trim().split(/\s+/)[0];
  const saudacao = `${getSaudacao(agora)}, ${primeiroNome}!`;
  const progresso = resumo.data?.meuProgresso;
  const meta = resumo.data?.sessoesPorSemana;
  const jogoComMeta = usuario.modoInicio === "Jogo" && progresso && meta;
  const avatar = (
    <Avatar
      nome={usuario.nomeExibicao}
      id={usuario.id}
      size={jogoComMeta ? 42 : 44}
    />
  );

  return (
    <>
      <header className="flex items-center gap-3">
        {/* ADR 0104: os dias seguidos num selo no canto do avatar, sem roubar a largura da saudação. */}
        <div className="relative shrink-0">
          {jogoComMeta ? (
            <ProgressRing
              label="Seu progresso nesta semana"
              valor={progresso.sessoesVerificadas}
              provisorio={progresso.sessoesProvisorias}
              max={meta}
              size={58}
              stroke={5}
              segmentado
            >
              {avatar}
            </ProgressRing>
          ) : (
            avatar
          )}
          {(resumo.data?.meusDiasSeguidos ?? 0) > 0 && (
            <DiasSeguidosSelo dias={resumo.data!.meusDiasSeguidos} />
          )}
        </div>
        {jogoComMeta ? (
          <SaudacaoAlternada
            saudacao={{ linha: hoje, titulo: saudacao }}
            progresso={(() => {
              const m = getMotivacao({
                verificadas: progresso.sessoesVerificadas,
                provisorias: progresso.sessoesProvisorias,
                meta,
                diasRestantes: progresso.diasRestantes,
                contaNestaSemana: progresso.contaNestaSemana,
              });
              return { linha: m.detalhe, titulo: m.titulo };
            })()}
            disputa={(() => {
              const proximo = resumo.data?.proximo;
              if (!proximo) return undefined;
              const d = getDisputa(proximo);
              return { linha: d.detalhe, titulo: d.titulo };
            })()}
          />
        ) : (
          <div className="min-w-0 flex-1">
            <p className="text-sm text-muted first-letter:uppercase">{hoje}</p>
            <h1 className="truncate text-3xl uppercase">{saudacao}</h1>
          </div>
        )}
        <SinoNotificacoes />
      </header>

      {usuario.modoInicio === "Jogo" ? (
        <>
          <InicioJogo
            grupoId={id}
            usuarioId={usuario.id}
            resumo={resumo.data}
          />
          <AvisoAvaliacao grupoId={id} />
        </>
      ) : (
        <InicioApp
          grupoId={id}
          papel={grupo.data.papel}
          usuarioId={usuario.id}
          resumo={resumo}
        />
      )}
    </>
  );
}

function InicioApp({
  grupoId: id,
  papel,
  usuarioId,
  resumo,
}: {
  grupoId: string;
  papel: Parameters<typeof canGerenciarDesafios>[0];
  usuarioId: string;
  resumo: ReturnType<typeof useResumoGrupo>;
}) {
  const feed = useAtividadesFeed(id, 4);
  const desafio = resumo.data?.desafio;
  const atividades = feed.data?.pages[0]?.atividades ?? [];

  return (
    <>
      <ConviteJogo />
      <CelebracaoConquista />

      <div className="mt-6">
        {resumo.isError && (
          <p role="alert" className="form-error">
            {getErrorMessage(resumo.error)}
          </p>
        )}
        {resumo.data && desafio && (
          <SuaSemana
            grupoId={id}
            desafioId={desafio.id}
            usuarioId={usuarioId}
            diasRestantes={resumo.data.meuProgresso?.diasRestantes}
          />
        )}
        {resumo.data && !desafio && (
          <div className="card">
            <EmptyState
              icon={Target}
              title="Ninguém lançou um desafio ainda"
              description={
                canGerenciarDesafios(papel)
                  ? "O grupo está sem meta no momento. Crie um desafio para começar."
                  : "O grupo está sem meta no momento. Peça a um administrador para criar um desafio."
              }
              action={
                canGerenciarDesafios(papel) ? (
                  <Link
                    to={`/grupos/${id}/desafios/novo`}
                    className="btn-primary"
                  >
                    Criar desafio
                  </Link>
                ) : undefined
              }
            />
          </div>
        )}
      </div>

      <AvisoAvaliacao grupoId={id} />

      <SectionTitle
        action={
          <Link
            to={`/grupos/${id}/atividades`}
            className="alvo-toque text-sm font-semibold text-link"
          >
            Ver todas
          </Link>
        }
      >
        Atividades recentes
      </SectionTitle>
      {feed.isError && (
        <p role="alert" className="form-error">
          {getErrorMessage(feed.error)}
        </p>
      )}
      {feed.data && atividades.length === 0 && (
        <p className="card p-4 text-sm text-muted">
          Quando alguém do grupo registrar um treino, ele aparece aqui.
        </p>
      )}
      <div className="grid gap-3 lg:grid-cols-2">
        {atividades.map((atividade) => (
          <FeedAtividade key={atividade.id} atividade={atividade} />
        ))}
      </div>
    </>
  );
}
