import { Camera } from "lucide-react";
import { useEffect, useState } from "react";
import { Dialog } from "@/components/Dialog";
import { useToast } from "@/components/Toast";
import {
  type EvidenciaPreparada,
  type TipoAtividade,
  tipoAtividadeLabels,
} from "@/features/atividades";
import { getErrorMessage } from "@/services/api";
import { CapturaPose } from "./CapturaPose";
import { CartaJogo } from "./CartaJogo";
import { EscolherTipo } from "./EscolherTipo";
import type { CartaMao } from "./useCartas";
import {
  type PreviaConvocacao,
  useConvocar,
  useConvocarImitaEu,
  usePreviaConvocacao,
} from "./useConvocacoes";

/**
 * Configura e joga uma carta Global: no TODO MUNDO (decisão 0091), o anfitrião escolhe o tipo de treino; no
 * IMITA EU! (decisão 0094), tira a foto da pose. A galera do grupo é convocada por 7 dias. O servidor diz
 * quantos serão convidados e o que impede convocar agora.
 */
export function ConvocarGalera({
  grupoId,
  carta,
  onClose,
}: {
  grupoId: string;
  carta: CartaMao | null;
  onClose: () => void;
}) {
  return (
    <Dialog open={carta !== null} title="Convocar a galera" onClose={onClose}>
      {carta && <Conteudo grupoId={grupoId} carta={carta} onClose={onClose} />}
    </Dialog>
  );
}

function Conteudo({
  grupoId,
  carta,
  onClose,
}: {
  grupoId: string;
  carta: CartaMao;
  onClose: () => void;
}) {
  const previa = usePreviaConvocacao(grupoId, carta.id);
  const convocar = useConvocar(grupoId);
  const { showToast } = useToast();
  const [tipo, setTipo] = useState<TipoAtividade | null>(null);

  if (previa.isPending)
    return (
      <p role="status" className="py-6 text-center text-sm text-muted">
        Carregando…
      </p>
    );
  if (previa.isError)
    return (
      <p role="alert" className="form-error">
        {getErrorMessage(previa.error)}
      </p>
    );

  const p = previa.data;
  if (carta.codigo === "ImitaEu")
    return (
      <ConteudoImitaEu
        grupoId={grupoId}
        carta={carta}
        previa={p}
        onClose={onClose}
      />
    );
  const nomeTipo = tipo ? tipoAtividadeLabels[tipo] : null;

  return (
    <div className="space-y-4">
      <div className="flex gap-3">
        <CartaJogo carta={carta} />
        <div className="min-w-0 text-sm">
          <p className="font-semibold">
            "Essa semana todo mundo vai de {nomeTipo ?? "…"}!"
          </p>
          <ul className="mt-2 space-y-1 text-muted">
            <li>
              Vale por {p.duracaoDias} dias. Quem cumpre um treino verificado do
              tipo ganha +{p.recompensa} EN, você também.
            </li>
            <RegrasConvocacao previa={p} />
          </ul>
        </div>
      </div>

      {p.bloqueio ? (
        <p role="alert" className="form-error">
          {p.mensagem}
        </p>
      ) : (
        <>
          <EscolherTipo
            legenda="Escolha o treino"
            tipos={p.tipos}
            valor={tipo ?? undefined}
            onChange={setTipo}
          />

          {nomeTipo && (
            <p aria-live="polite" className="text-sm">
              Você vai convocar a galera para fazer pelo menos um treino de{" "}
              <strong>{nomeTipo}</strong> nos próximos {p.duracaoDias} dias.
            </p>
          )}

          {convocar.isError && (
            <p role="alert" className="form-error">
              {getErrorMessage(convocar.error)}
            </p>
          )}

          <button
            type="button"
            className="btn-primary h-12 w-full"
            disabled={!tipo || convocar.isPending}
            onClick={() =>
              tipo &&
              convocar.mutate(
                { cartaId: carta.id, tipo },
                {
                  onSuccess: () => {
                    showToast("Galera convocada! 📣");
                    onClose();
                  },
                },
              )
            }
          >
            Convocar a galera
          </button>
        </>
      )}
    </div>
  );
}

/** As regras da Convocação, iguais nas duas cartas: quem é convidado, a FADIGA e a devolução. */
function RegrasConvocacao({ previa: p }: { previa: PreviaConvocacao }) {
  return (
    <>
      <li>
        {p.convidados === 1
          ? "1 pessoa da galera vai ser convidada."
          : `${p.convidados} pessoas da galera vão ser convidadas.`}{" "}
        Recusar ou não cumprir dá FADIGA.
      </li>
      {p.convidados > 0 && (
        <li>
          Você recebe +{p.devolucaoPorPessoa} EN de volta por pessoa da galera
          que cumprir ou recusar, e +{Math.floor(p.devolucaoPorPessoa / 2)} EN
          de quem aceitar e não cumprir ou deixar passar.
        </li>
      )}
    </>
  );
}

/**
 * O IMITA EU! (decisão 0094): primeiro a pose, com a câmera do app; depois o resumo e "Convocar a galera".
 * A foto pode ser refeita quantas vezes quiser antes de convocar.
 */
function ConteudoImitaEu({
  grupoId,
  carta,
  previa: p,
  onClose,
}: {
  grupoId: string;
  carta: CartaMao;
  previa: PreviaConvocacao;
  onClose: () => void;
}) {
  const convocar = useConvocarImitaEu(grupoId);
  const { showToast } = useToast();
  const [camera, setCamera] = useState(false);
  const [erro, setErro] = useState<string | null>(null);
  const [foto, setFoto] = useState<{
    preparada: EvidenciaPreparada;
    previa: string;
  } | null>(null);

  useEffect(
    () => () => {
      if (foto) URL.revokeObjectURL(foto.previa);
    },
    [foto],
  );

  if (p.bloqueio)
    return (
      <div className="space-y-4">
        <CartaJogo carta={carta} />
        <p role="alert" className="form-error">
          {p.mensagem}
        </p>
      </div>
    );

  const mensagemErro =
    erro ?? (convocar.isError ? getErrorMessage(convocar.error) : null);

  return (
    <div className="space-y-4">
      <div className="flex gap-3">
        <CartaJogo carta={carta} />
        <div className="min-w-0 text-sm">
          <p className="font-semibold">"Imita eu!"</p>
          <ul className="mt-2 space-y-1 text-muted">
            <li>
              Você faz uma pose na foto. Por {p.duracaoDias} dias, a galera
              imita em todo dia de treino, e quem acertar todas ganha +
              {p.recompensa} EN, você também. Hoje, essa foto já é a sua pose.
            </li>
            <RegrasConvocacao previa={p} />
          </ul>
        </div>
      </div>

      <div>
        <p className="mb-2 text-center text-sm font-semibold">
          {foto ? "Sua pose" : "Faça a pose"}
        </p>
        {foto ? (
          <img
            src={foto.previa}
            alt="Sua pose"
            className="mx-auto aspect-[3/4] w-40 rounded-xl border-2 border-outline object-cover"
          />
        ) : (
          <button
            type="button"
            onClick={() => setCamera(true)}
            className="mx-auto grid aspect-[3/4] w-40 place-items-center rounded-xl border-2 border-dashed border-outline bg-surface-muted text-sm font-semibold tap"
          >
            <span className="flex flex-col items-center gap-2 px-3 text-center">
              <Camera aria-hidden="true" className="size-8" />
              Faz a pose!
            </span>
          </button>
        )}
        <p className="mt-2 text-center text-xs text-muted">
          Um muque, um coração, um super-herói… Só não vale o que ninguém
          consegue imitar.
        </p>
      </div>

      {mensagemErro && (
        <p role="alert" className="form-error">
          {mensagemErro}
        </p>
      )}

      {foto ? (
        <div className="space-y-2">
          <button
            type="button"
            className="btn-primary h-12 w-full"
            disabled={convocar.isPending}
            onClick={() =>
              convocar.mutate(
                { cartaId: carta.id, foto: foto.preparada },
                {
                  onSuccess: () => {
                    showToast("Galera convocada! Agora é imitar 📸");
                    onClose();
                  },
                },
              )
            }
          >
            {convocar.isPending ? "Enviando…" : "Convocar a galera"}
          </button>
          <button
            type="button"
            className="btn-ghost w-full"
            disabled={convocar.isPending}
            onClick={() => {
              setFoto(null);
              setCamera(true);
            }}
          >
            Refazer a pose
          </button>
        </div>
      ) : (
        <button
          type="button"
          className="btn-primary h-12 w-full"
          onClick={() => setCamera(true)}
        >
          Tirar a foto da pose
        </button>
      )}

      <CapturaPose
        aberta={camera}
        onFechar={() => setCamera(false)}
        onFoto={(preparada, previa) => {
          setErro(null);
          setFoto({ preparada, previa });
        }}
        onErro={setErro}
      />
    </div>
  );
}
