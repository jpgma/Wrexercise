import { Zap } from "lucide-react";
import { useState } from "react";
import { Dialog } from "@/components/Dialog";
import { SectionTitle } from "@/components/PageHeader";
import { getErrorMessage } from "@/services/api";
import { type DetalhamentoEnergia, useEnergia } from "./useEnergia";

const formatador = new Intl.NumberFormat("pt-BR");

/** Selo com o saldo, como placar. Some enquanto carrega ou se a consulta falhar. */
export function SaldoEnergia() {
  const energia = useEnergia();
  if (!energia.data) return null;
  return <SeloEnergia saldo={energia.data.saldo} />;
}

/**
 * O selo da FADIGA como botão: tocar explica o que ela é e de onde vem. Fica fora do link do saldo,
 * que leva à Loja. Sem FADIGA, não aparece.
 */
export function FadigaExplicada() {
  const energia = useEnergia();
  const [aberta, setAberta] = useState(false);
  const restante = energia.data?.fadigaRestante ?? 0;
  if (restante <= 0) return null;
  const treinos =
    restante === 1
      ? "Seu próximo treino verificado não rende"
      : `Seus próximos ${restante} treinos verificados não rendem`;

  return (
    <>
      <button
        type="button"
        aria-haspopup="dialog"
        className="grid min-h-11 shrink-0 place-items-center tap"
        onClick={() => setAberta(true)}
      >
        <SeloFadiga restante={restante} />
      </button>
      <Dialog open={aberta} title="Fadiga" onClose={() => setAberta(false)}>
        <p className="text-sm">
          {treinos} EN, nem os bônus. A Energia que você já tem não muda, e o
          treino conta normalmente no desafio. Metas, cartas cumpridas e
          Convocações continuam rendendo.
        </p>
        <p className="mt-3 text-sm">
          Sem gás, você não joga Provocações até recarregar, e o grupo vê a
          bateria fraca na praça.
        </p>
        <ul className="mt-3 list-disc space-y-1 pl-5 text-sm text-muted">
          <li>
            Recusar uma carta: 3 treinos, ou +1 se já estiver cansado (até 5).
          </li>
          <li>Deixar o prazo vencer: 3 treinos.</li>
          <li>Aceitar e não cumprir: 2 treinos.</li>
          <li>Cumprir uma carta recebida recarrega 1 treino na hora ⚡</li>
        </ul>
      </Dialog>
    </>
  );
}

/**
 * A FADIGA ativa: bateria fraca e quantos treinos ainda não rendem EN (decisões 0059 e 0095). Sem FADIGA, não aparece.
 * O aviso de mudança vem do toast; o selo não é uma região viva.
 */
function SeloFadiga({ restante }: { restante: number }) {
  if (restante <= 0) return null;
  const aviso =
    restante === 1
      ? "FADIGA: seu próximo treino não rende EN."
      : `FADIGA: seus próximos ${restante} treinos não rendem EN.`;
  return (
    <span className="chip chip-danger gap-1 text-xs uppercase" title={aviso}>
      <img
        src="/fadiga.png"
        alt=""
        width={16}
        height={16}
        className="shrink-0 [image-rendering:pixelated]"
      />
      <span className="sr-only">{aviso}</span>
      <span aria-hidden="true">
        Fadiga <span className="font-score font-normal">{restante}</span>
      </span>
    </span>
  );
}

function SeloEnergia({ saldo }: { saldo: number }) {
  const valor = formatador.format(saldo);
  return (
    <p className="badge badge-game text-xs" title="Energia">
      <span className="sr-only">Energia: {valor}</span>
      <Zap aria-hidden="true" className="size-3.5" />
      <span aria-hidden="true" className="font-score text-sm font-normal">
        {valor}
      </span>
      <span aria-hidden="true">EN</span>
    </p>
  );
}

const origens: { chave: keyof DetalhamentoEnergia; rotulo: string }[] = [
  { chave: "atividades", rotulo: "Atividades verificadas" },
  { chave: "bonus", rotulo: "Bônus de treino" },
  { chave: "metas", rotulo: "Semanas com a meta cumprida" },
  { chave: "sequencias", rotulo: "Sequências de semanas" },
  { chave: "diasSeguidos", rotulo: "Dias seguidos (7, 14 e 30)" },
  { chave: "desafios", rotulo: "Desafios concluídos" },
  { chave: "jogadas", rotulo: "Cartas cumpridas" },
  { chave: "rivais", rotulo: "Rivais vencidos" },
  {
    chave: "convocacoes",
    rotulo: "Cartas Globais (missões, melhor pose e devoluções)",
  },
  { chave: "despertador", rotulo: "Colegas acordados com a Cutucada" },
  {
    chave: "devolucoes",
    rotulo: "Cartas não cumpridas (metade de volta; recusadas, tudo)",
  },
  { chave: "fadiga", rotulo: "FADIGA (treinos sem EN)" },
];

/** Seção do Perfil: saldo e de onde veio a Energia ganha. */
export function EnergiaPerfil() {
  const energia = useEnergia();

  return (
    <>
      <SectionTitle>Energia</SectionTitle>
      {energia.isError && (
        <p role="alert" className="form-error">
          {getErrorMessage(energia.error)}
        </p>
      )}
      {energia.data && (
        <div className="card p-4">
          <div className="flex items-center justify-between gap-3">
            <p className="text-sm text-muted">
              Use a Energia para comprar cartas no modo Jogo.
            </p>
            <SeloEnergia saldo={energia.data.saldo} />
          </div>
          {energia.data.fadigaRestante > 0 && (
            <p className="mt-3 flex items-center gap-2 text-sm">
              <SeloFadiga restante={energia.data.fadigaRestante} />
              <span aria-hidden="true" className="text-muted">
                {energia.data.fadigaRestante === 1
                  ? "Seu próximo treino não rende EN."
                  : `Seus próximos ${energia.data.fadigaRestante} treinos não rendem EN.`}
              </span>
            </p>
          )}
          <dl className="mt-3 divide-y divide-border text-sm">
            {origens
              .filter(
                ({ chave }) =>
                  chave !== "fadiga" || energia.data.detalhamento.fadiga !== 0,
              )
              .map(({ chave, rotulo }) => (
                <div
                  key={chave}
                  className="flex items-baseline justify-between gap-3 py-2"
                >
                  <dt className="text-muted">{rotulo}</dt>
                  <dd className="font-semibold tabular-nums">
                    {formatador.format(energia.data.detalhamento[chave])} EN
                  </dd>
                </div>
              ))}
          </dl>
        </div>
      )}
    </>
  );
}
