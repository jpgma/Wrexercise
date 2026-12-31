import { Check, Moon, Zap } from "lucide-react";
import { Link } from "react-router";
import { SectionTitle } from "@/components/PageHeader";
import { useToast } from "@/components/Toast";
import { getErrorMessage } from "@/services/api";
import { CartaJogo, nomeTipoCarta } from "./CartaJogo";
import {
  type Carta,
  type Descanso,
  useComprarCarta,
  useComprarDescanso,
  useLoja,
} from "./useCartas";

function ItemLoja({
  carta,
  saldo,
  maoCheia,
}: {
  carta: Carta;
  saldo: number;
  maoCheia: boolean;
}) {
  const comprar = useComprarCarta();
  const { showToast } = useToast();
  const faltam = carta.preco - saldo;

  return (
    <li className="card flex gap-4 p-4">
      <CartaJogo carta={carta} />
      <div className="flex min-w-0 flex-1 flex-col">
        <span
          className={`badge self-start shadow-none ${carta.tipo === "Global" ? "bg-reward text-on-reward" : "bg-surface-muted text-foreground"}`}
        >
          {nomeTipoCarta[carta.tipo]}
        </span>
        <p className="mt-2 text-sm">{carta.efeito}</p>
        {carta.tipo === "Global" && (
          <p className="mt-1 text-xs text-muted">Dura 7 dias.</p>
        )}
        <div className="mt-auto pt-3">
          {comprar.isError && (
            <p role="alert" className="form-error mb-2">
              {getErrorMessage(comprar.error)}
            </p>
          )}
          <button
            type="button"
            className="btn-secondary h-11 w-full px-3"
            disabled={faltam > 0 || maoCheia || comprar.isPending}
            onClick={() =>
              comprar.mutate(carta.codigo, {
                onSuccess: () => showToast(`${carta.nome} foi para a sua Mão.`),
              })
            }
          >
            <Zap aria-hidden="true" className="size-4" />
            Comprar por {carta.preco} EN
          </button>
          {faltam > 0 && (
            <p className="mt-1 text-xs text-muted">Faltam {faltam} EN.</p>
          )}
          {/* O aviso some em 3 segundos: o passo seguinte fica aqui, onde a pessoa acabou de tocar. */}
          {comprar.isSuccess &&
            (carta.tipo === "Resposta" ? (
              <p className="mt-2 flex items-center gap-1 text-sm font-semibold">
                <Check aria-hidden="true" className="size-4 shrink-0" />
                Na sua Mão, pra próxima carta que chegar
              </p>
            ) : (
              <Link
                to="/"
                className="alvo-toque mt-2 flex items-center gap-1 text-sm font-semibold text-link"
              >
                <Check aria-hidden="true" className="size-4 shrink-0" />
                Na sua Mão · Jogar na praça
              </Link>
            ))}
        </div>
      </div>
    </li>
  );
}

/**
 * O Descanso (ADR 0104): não é carta e não ocupa a Mão. Segura os dias seguidos num dia sem treino, sozinho.
 */
function SecaoDescanso({
  descanso,
  saldo,
}: {
  descanso: Descanso;
  saldo: number;
}) {
  const comprar = useComprarDescanso();
  const { showToast } = useToast();
  if (!descanso.modoJogo) return null;
  const guardado = descanso.guardados >= descanso.maxGuardados;
  const faltam = descanso.preco - saldo;

  return (
    <section>
      <SectionTitle>Descanso</SectionTitle>
      <p className="-mt-1 mb-3 text-sm text-muted">
        Para os seus dias seguidos. Não vai para a Mão.
      </p>
      <div className="card flex gap-4 p-4">
        <div
          aria-hidden="true"
          className="grid size-16 shrink-0 place-items-center rounded-xl bg-game text-on-game"
        >
          <Moon className="size-8" />
        </div>
        <div className="flex min-w-0 flex-1 flex-col">
          <p className="text-sm">
            Segura os seus dias seguidos num dia sem treino. Entra sozinho
            quando a sequência tem 3 dias ou mais, no máximo 1 por semana. Dá
            pra comprar hoje e salvar ontem.
          </p>
          <p className="mt-1 text-xs text-muted">
            Você guarda 1. Ganha um de graça aos 7 e aos 30 dias seguidos.
          </p>
          {descanso.usadoEstaSemana && (
            <p className="mt-1 text-xs text-muted">
              Um Descanso já segurou um dia nesta semana.
            </p>
          )}
          <div className="mt-auto pt-3">
            {comprar.isError && (
              <p role="alert" className="form-error mb-2">
                {getErrorMessage(comprar.error)}
              </p>
            )}
            {guardado ? (
              <p className="flex h-11 items-center gap-1 text-sm font-semibold">
                <Check aria-hidden="true" className="size-4 shrink-0" />
                Descanso guardado
              </p>
            ) : (
              <>
                <button
                  type="button"
                  className="btn-secondary h-11 w-full px-3"
                  disabled={faltam > 0 || comprar.isPending}
                  onClick={() =>
                    comprar.mutate(undefined, {
                      onSuccess: () => showToast("Descanso guardado 😴"),
                    })
                  }
                >
                  <Zap aria-hidden="true" className="size-4" />
                  Comprar por {descanso.preco} EN
                </button>
                {faltam > 0 && (
                  <p className="mt-1 text-xs text-muted">Faltam {faltam} EN.</p>
                )}
              </>
            )}
          </div>
        </div>
      </div>
    </section>
  );
}

function SecaoLoja({
  titulo,
  descricao,
  cartas,
  saldo,
  maoCheia,
}: {
  titulo: string;
  descricao: string;
  cartas: Carta[];
  saldo: number;
  maoCheia: boolean;
}) {
  // Sem cartas, a seção some: as Globais só vêm com a flag TodoMundo ligada (ADR 0092).
  if (cartas.length === 0) return null;
  return (
    <section>
      <SectionTitle>{titulo}</SectionTitle>
      <p className="-mt-1 mb-3 text-sm text-muted">{descricao}</p>
      <ul className="space-y-3">
        {cartas.map((carta) => (
          <ItemLoja
            key={carta.codigo}
            carta={carta}
            saldo={saldo}
            maoCheia={maoCheia}
          />
        ))}
      </ul>
    </section>
  );
}

/** A Loja: as Provocações e as Respostas à venda e a Mão de quem compra. */
export function LojaCartas() {
  const loja = useLoja();

  if (loja.isPending) {
    return (
      <p role="status" className="py-8 text-center text-sm text-muted">
        Carregando…
      </p>
    );
  }

  if (loja.isError) {
    return (
      <p role="alert" className="form-error">
        {getErrorMessage(loja.error)}
      </p>
    );
  }

  const { saldo, limiteMao, catalogo, mao, descanso } = loja.data;
  const maoCheia = mao.length >= limiteMao;

  return (
    <>
      <div className="card flex items-center justify-between gap-3 p-4">
        <div>
          <p className="eyebrow">Seu saldo</p>
          <p className="font-score text-3xl text-game">
            {saldo} <span className="text-base">EN</span>
          </p>
        </div>
        <div className="text-right">
          <p className="eyebrow">Sua Mão</p>
          <p className="font-score text-3xl">
            {mao.length}
            <span className="text-base text-muted">/{limiteMao}</span>
          </p>
        </div>
      </div>
      <p className="mt-3 text-sm text-muted">
        {maoCheia
          ? "A sua Mão está cheia. Jogue uma carta para abrir espaço."
          : "Compre uma Provocação e jogue num colega na praça. Se a pessoa cumprir, os dois ganham Energia."}
      </p>
      <p className="mt-1 text-sm text-muted">
        Você ganha EN com treinos verificados, metas da semana e cartas
        cumpridas.
      </p>

      <SecaoLoja
        titulo="Provocações"
        descricao="Jogue para um colega tocando no avatar dele. A carta jogada não volta: se ele cumprir, você recebe o preço de volta; se não, metade."
        cartas={catalogo.filter((c) => c.tipo === "Provocacao")}
        saldo={saldo}
        maoCheia={maoCheia}
      />
      <SecaoLoja
        titulo="Respostas"
        descricao="Use ao aceitar uma Provocação. A carta é gasta quando você a usa."
        cartas={catalogo.filter((c) => c.tipo === "Resposta")}
        saldo={saldo}
        maoCheia={maoCheia}
      />
      <SecaoLoja
        titulo="Globais"
        descricao="Valem para a galera toda: toque na carta da Mão para convocar o grupo. Cada pessoa da galera devolve uma parte do preço: inteira se cumprir ou recusar, metade se não cumprir."
        cartas={catalogo.filter((c) => c.tipo === "Global")}
        saldo={saldo}
        maoCheia={maoCheia}
      />
      <SecaoDescanso descanso={descanso} saldo={saldo} />
    </>
  );
}
