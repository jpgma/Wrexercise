import { ImageOff, Play } from "lucide-react";
import { useState } from "react";
import { DetalhesEvidencia } from "./DetalhesEvidencia";
import { GaleriaEvidencias, type LegendaGaleria } from "./GaleriaEvidencias";
import { SeloCameraDoApp } from "./SeloCameraDoApp";
import { SeloPercurso } from "./SeloPercurso";
import { SeloPrint } from "./SeloPrint";
import type { Evidencia } from "./types";
import { useGaleria } from "./useGaleria";

export function EvidenciasAtividade({
  atividadeId,
  evidencias,
  legenda,
}: {
  atividadeId: string;
  evidencias: Evidencia[];
  legenda: LegendaGaleria;
}) {
  const galeria = useGaleria(atividadeId);
  const [atual, setAtual] = useState(0);
  const total = evidencias.length;

  if (total === 0) {
    return (
      <div className="flex items-center justify-center gap-2 bg-surface-muted px-4 py-5 text-sm text-muted">
        <ImageOff aria-hidden="true" className="size-4 shrink-0" />
        Sem comprovante anexado
      </div>
    );
  }

  const indiceAtual = Math.min(atual, total - 1);
  const evidenciaAtual = evidencias[indiceAtual]!;

  return (
    <>
      <div className="relative">
        <div
          onScroll={(event) => {
            const trilho = event.currentTarget;
            setAtual(Math.round(trilho.scrollLeft / trilho.clientWidth));
          }}
          className="flex snap-x snap-mandatory overflow-x-auto [scrollbar-width:none]"
        >
          {evidencias.map((evidencia, i) => (
            <div
              key={evidencia.id}
              className="relative w-full shrink-0 snap-center"
            >
              <button
                type="button"
                onClick={() => galeria.abrir(i)}
                aria-label={
                  evidencia.tipo === "Video"
                    ? `Assistir ao vídeo ${i + 1} de ${total}`
                    : `Ampliar comprovante ${i + 1} de ${total}`
                }
                className="relative w-full cursor-zoom-in focus-visible:-outline-offset-4"
              >
                {evidencia.tipo === "Video" ? (
                  <>
                    {/* Só o começo do arquivo (metadados e o primeiro quadro); toca na galeria. */}
                    <video
                      src={evidencia.url}
                      poster={`${evidencia.url}/miniatura`}
                      preload="metadata"
                      muted
                      playsInline
                      className="pointer-events-none aspect-[4/3] w-full bg-lightbox object-contain"
                    />
                    <span className="absolute inset-0 grid place-items-center">
                      <span className="grid size-14 place-items-center rounded-full bg-lightbox/60 text-on-lightbox">
                        <Play
                          aria-hidden="true"
                          className="size-7 fill-current"
                        />
                      </span>
                    </span>
                  </>
                ) : (
                  <img
                    src={evidencia.url}
                    alt=""
                    className="aspect-[4/3] w-full object-cover"
                    loading="lazy"
                  />
                )}
                {evidencia.gravadaNoApp && (
                  <SeloCameraDoApp className="absolute top-3 left-3" />
                )}
                {evidencia.print && (
                  <SeloPrint className="absolute top-3 left-3" />
                )}
                {evidencia.origemDataCaptura === "Percurso" && (
                  <SeloPercurso className="absolute top-3 left-3" />
                )}
              </button>
            </div>
          ))}
        </div>

        {total > 1 && (
          <div
            aria-hidden="true"
            className="pointer-events-none absolute inset-x-0 bottom-3 flex justify-center"
          >
            <div className="flex gap-1.5 rounded-full bg-lightbox/45 px-2 py-1.5">
              {evidencias.map((evidencia, i) => (
                <span
                  key={evidencia.id}
                  className={`size-1.5 rounded-full transition-colors ${
                    i === atual ? "bg-on-lightbox" : "bg-on-lightbox/45"
                  }`}
                />
              ))}
            </div>
          </div>
        )}
      </div>

      {/* Os detalhes do comprovante que está na tela (ADR 0080). */}
      <DetalhesEvidencia
        key={evidenciaAtual.id}
        evidencia={evidenciaAtual}
        indice={indiceAtual}
        momento={legenda}
      />

      <GaleriaEvidencias
        aberta={galeria.aberta}
        indiceInicial={galeria.indiceInicial}
        evidencias={evidencias}
        legenda={legenda}
        onFechar={galeria.fechar}
      />
    </>
  );
}
