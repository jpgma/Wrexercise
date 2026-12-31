import { useState } from "react";
import { Link } from "react-router";
import { SectionTitle } from "@/components/PageHeader";
import { useSessao } from "@/features/autenticacao";
import { getErrorMessage } from "@/services/api";
import { FotoRotulada } from "./HoraDaPose";
import { primeiroNome } from "./textosCartas";
import {
  type Convocacao,
  type FotoAlbum,
  urlEvidencia,
  useVotarMelhorPose,
} from "./useConvocacoes";

/** "fecha em 2 dias", "fecha em 5 h" ou "fecha em menos de 1 h". */
function fechaEm(fim: string, agora = Date.now()) {
  const horas = Math.floor((new Date(fim).getTime() - agora) / 3_600_000);
  if (horas >= 24) return `fecha em ${Math.round(horas / 24)} dias`;
  return horas >= 1 ? `fecha em ${horas} h` : "fecha em menos de 1 h";
}

/**
 * O álbum do IMITA EU! (decisão 0094): a pose original e a foto de cada pessoa que cumpriu. Depois do prazo,
 * o grupo vota na melhor pose por 48 horas; quem empata em primeiro ganha o bônus. A versão `compacta`, na
 * praça, é uma tira de fotos com o atalho para votar.
 */
export function AlbumPoses({
  grupoId,
  convocacao: c,
  compacto = false,
}: {
  grupoId: string;
  convocacao: Convocacao;
  compacto?: boolean;
}) {
  const album = c.album ?? [];
  if (album.length === 0) return null;
  return compacto ? (
    <TiraAlbum grupoId={grupoId} convocacao={c} album={album} />
  ) : (
    <GradeAlbum grupoId={grupoId} convocacao={c} album={album} />
  );
}

function TiraAlbum({
  grupoId,
  convocacao: c,
  album,
}: {
  grupoId: string;
  convocacao: Convocacao;
  album: FotoAlbum[];
}) {
  const votacao = c.votacao;
  return (
    <div className="mt-3 border-t border-border pt-3">
      <p className="text-xs font-semibold uppercase">Álbum do IMITA EU!</p>
      <ul className="mt-2 flex gap-1.5 overflow-x-auto pb-1 [scrollbar-width:none]">
        {album.map((f) => (
          <li key={f.evidenciaId} className="relative w-12 shrink-0">
            <img
              src={urlEvidencia(f.atividadeId, f.evidenciaId)}
              alt={`Pose de ${primeiroNome(f.nomeExibicao)}`}
              loading="lazy"
              className={`aspect-[3/4] w-full rounded-lg border-2 object-cover ${f.vencedora ? "border-reward" : "border-outline"}`}
            />
            {f.vencedora && (
              <span
                aria-hidden="true"
                className="absolute -top-2 -right-1 text-base"
              >
                👑
              </span>
            )}
          </li>
        ))}
      </ul>
      {votacao?.aberta && (
        <Link
          to={`/grupos/${grupoId}/convocacoes/${c.id}`}
          className="btn-primary mt-2 h-11 w-full"
        >
          {votacao.meuVoto ? "Trocar meu voto" : "Votar na melhor pose"}
        </Link>
      )}
    </div>
  );
}

function GradeAlbum({
  grupoId,
  convocacao: c,
  album,
}: {
  grupoId: string;
  convocacao: Convocacao;
  album: FotoAlbum[];
}) {
  const usuarioId = useSessao().data?.id;
  const votar = useVotarMelhorPose(grupoId, c.id);
  const votacao = c.votacao;
  const [escolhida, setEscolhida] = useState<string | null>(null);
  const aberta = votacao?.aberta === true;

  return (
    <section>
      <SectionTitle>Álbum do IMITA EU!</SectionTitle>
      {votacao ? (
        <p className="mb-3 text-sm text-muted" aria-live="polite">
          {aberta
            ? `Votação da melhor pose aberta: toque numa foto e vote. Quem levar mais votos ganha +${votacao.bonus} EN (${fechaEm(votacao.fechaEm)}).`
            : album.some((f) => f.vencedora)
              ? `Votação encerrada. Melhor pose: +${votacao.bonus} EN 👑`
              : "Votação encerrada, sem votos."}
        </p>
      ) : (
        c.situacao === "Encerrada" && (
          <p className="mb-3 text-sm text-muted">
            Com uma foto só, não teve votação da melhor pose.
          </p>
        )
      )}

      <ul className="grid grid-cols-2 gap-3 sm:grid-cols-3">
        {c.referenciaUrl && (
          <li>
            <FotoRotulada
              rotulo={`Original · ${primeiroNome(c.anfitriaoNome)}`}
              url={`${c.referenciaUrl}/miniatura`}
            />
          </li>
        )}
        {album.map((f) => {
          const minha = f.usuarioId === usuarioId;
          const selecionada = escolhida === f.evidenciaId;
          const votada = votacao?.meuVoto === f.evidenciaId;
          const foto = (
            <FotoRotulada
              rotulo={primeiroNome(f.nomeExibicao)}
              url={urlEvidencia(f.atividadeId, f.evidenciaId)}
              destaque={f.vencedora || selecionada || votada}
            />
          );
          return (
            <li key={f.evidenciaId} className="relative">
              {aberta && !minha ? (
                <button
                  type="button"
                  aria-pressed={selecionada}
                  aria-label={`Escolher a pose de ${primeiroNome(f.nomeExibicao)}${votada ? " (seu voto)" : ""}`}
                  onClick={() => setEscolhida(f.evidenciaId)}
                  className={`block w-full rounded-xl tap ${selecionada ? "ring-4 ring-reward" : ""}`}
                >
                  {foto}
                </button>
              ) : (
                foto
              )}
              {votada && (
                <span className="absolute top-1.5 left-1.5 chip bg-reward px-1.5 text-2xs text-on-reward">
                  Seu voto
                </span>
              )}
              {f.vencedora && (
                <span className="absolute top-1.5 right-1.5 chip bg-reward px-1.5 text-2xs text-on-reward">
                  👑 Melhor pose
                </span>
              )}
              {f.votos !== null && (
                <p className="mt-1 text-center text-xs text-muted">
                  {f.votos === 1 ? "1 voto" : `${f.votos} votos`}
                </p>
              )}
            </li>
          );
        })}
      </ul>

      {aberta && (
        <div className="mt-4">
          {votar.isError && (
            <p role="alert" className="form-error mb-2">
              {getErrorMessage(votar.error)}
            </p>
          )}
          <button
            type="button"
            className="btn-primary h-12 w-full"
            disabled={
              !escolhida || votar.isPending || escolhida === votacao?.meuVoto
            }
            onClick={() =>
              escolhida &&
              votar.mutate(escolhida, { onSuccess: () => setEscolhida(null) })
            }
          >
            {votar.isPending ? "Votando…" : "Votar nessa"}
          </button>
        </div>
      )}
    </section>
  );
}
