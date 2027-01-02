# Wrexercise — Feature summary

> **Language:** This document uses ASD-STE100 Simplified Technical English. It is the only document in English in the repository. It gives agents and people a short, complete list of the features of the application, for example to discuss changes.
>
> **Maintenance:** Each change that adds, removes or changes a feature must update this document in the same change (see `AGENTS.md`).
>
> **Source of truth:** If this document and the code or the decisions in `docs/decisoes/` do not agree, the code and the decisions are correct. Correct this document.

## 1. Purpose of the application

Wrexercise is a private web application for small groups of friends. It helps them to exercise regularly.

A group sets one weekly goal, for example "4 days with 60 minutes each week". The activities of one day add up. A challenge can also have goals for types of activity, for example "or 20 minutes of running". Each member records his or her exercise sessions. The other members examine each session and give a reaction. The reactions decide if the session is valid. Only valid sessions count for the goal.

The application is a Progressive Web App (PWA). The interface is in Brazilian Portuguese and is for smartphones first.

## 2. Terms

The code uses Portuguese names for the terms of the domain. This document uses the English words in the table.

| English word in this document | Name in the code | Name in the interface |
|---|---|---|
| user | `Usuario` | — |
| session (login) | `Sessao` | — |
| group | `Grupo` | Grupo |
| member | `Membro` | Membro |
| role | `Papel` | — |
| owner | `Proprietario` | Proprietário |
| administrator | `Administrador` | Administrador |
| invitation | `Convite` | Convite |
| challenge | `Desafio` | Desafio, Meta do grupo |
| goal | `Meta` | Meta |
| type goal | `MetaPorTipo` | Meta por tipo |
| week | `Semana` | Semana |
| activity | `Atividade` | Atividade, treino |
| live workout | `EmAndamento` (status) | Treino ao vivo, "AO VIVO" |
| cheer | `Torcida` | Torcer, torcida |
| live partnership | `Parceria` | Treinar junto |
| route | `Percurso` | Percurso, "Gravar o percurso e mostrar ao grupo" |
| personal record | `Recorde` | Novo recorde |
| evidence | `Evidencia` | Comprovante |
| proof method | `Comprovacao` | — |
| reviewer | `Revisor` | — |
| reaction | `Reacao` | Reação |
| comment | `Comentario` | Comentário |
| administrative review | `Revisao` | Revisão administrativa |
| ranking | `Classificacao` | Classificação |
| streak | `Sequencia` | Semanas seguidas |
| achievement | `Conquista` | Conquista |
| notification | `Notificacao` | Notificação |

Reaction types (the code names are also used in the interface):

| Code name | Symbol | Interface text | Meaning |
|---|---|---|---|
| `Kudos` | 💪 | "Dar moral", "deu moral" | The activity is valid. |
| `Suspeito` | 🤨 | "Suspeito" | The activity must be examined. |
| `Rejeitar` | ❌ | "Rejeitar" | The activity is not valid. |

## 3. Accounts and login

### 3.1. Create an account

- A person can create an account only with an invitation link. The account, the login session and the entry into the group occur in one operation.
- If the system refuses the invitation, the system does not create the account.
- If the request has no invitation, the system refuses it with the code `CADASTRO_FECHADO`.
- Data for an account: display name (1 to 80 characters), e-mail (unique, maximum 254 characters) and password (8 to 128 characters).
- If the e-mail is already in use, the system tells the person.

### 3.1.1. First setup (`ConfiguracaoInicial`)

- When the application has no `Usuario`, the page `/configuracao-inicial` creates the first account. The data are the same as in section 3.1, without an invitation.
- The first account and its login session occur in one operation. After that, the user goes to the home page.
- The first user is a normal `Usuario`. The user has no global role. The user creates a `Grupo`, becomes its `Proprietario` and sends the invitations.
- While no `Usuario` exists, the pages `/entrar` and `/criar-conta` send the person to `/configuracao-inicial`.
- When one `Usuario` exists, the page closes for ever. The page sends the person to `/entrar`. The system refuses new requests with the code `CONFIGURACAO_JA_CONCLUIDA`.
- If two requests arrive at the same time, the system creates only one account.
- The page has no secret code. The first person who opens the page creates the account. The operator opens the application address right after the installation.
- The operator does not need a setting for this. There is no `Autenticacao:CadastroAberto`.

### 3.2. Log in and log out

- The user logs in with e-mail and password.
- The login stays active for 30 days. Each day that the user uses the application, the 30 days start again.
- Each device has its own login session. "Sair" closes only the session on the current device.
- If the e-mail or the password is incorrect, the message is the same. Thus the login page does not show which e-mails exist.
- The system accepts a maximum of 10 login and account attempts each minute from one IP address.

### 3.3. Change the account data

The Settings page ("Configurações") has these functions:

- Change the display name.
- Change the password. The user must type the current password. The system then closes all the other login sessions of the user.
- Turn on or turn off the notifications on this device (see 11.1).
- Install the application (see 13.1).
- Disconnect a connected app, for example Movr (see 7.1.1).
- Open the list of what is new in each version (see 13.4).
- Log out. The application asks for confirmation first.

The user cannot change the e-mail.

### 3.3.1. Home screen mode (`ModoInicio`)

- Each account has a home screen mode: `App` or `Jogo`. The mode is a setting of the account. It is the same on all devices.
- The default mode is `App`. A new account starts in `App`.
- `PUT /api/usuarios/eu/modo-inicio` changes the mode. The body is `{ "modoInicio": "App" }` or `{ "modoInicio": "Jogo" }`. Any other value gives the code `DADOS_INVALIDOS`. The response is the session, as for the change of the display name.
- The session (`GET /api/autenticacao/sessao`) has the field `modoInicio`.
- The mode does not change the goal, the verification, the ranking or the streaks.
- The page Settings has the section "Tela inicial" with the two modes. The change is saved at once, and the page shows a message.
- The `App` home screen shows an invitation card once. The card has the buttons "Experimentar" (changes the mode to `Jogo`) and "Agora não". The button "Agora não" hides the card for 400 days. The app saves this choice in the cookie `wx_convite_jogo_dispensado`.

### 3.3.2. Game home screen (scene)

- In the mode `Jogo`, the home screen of a group shows the scene and the notice of activities to review. The weekly ring is in the header, around the `Avatar` of the user. The ring has one segment for each activity of the weekly goal. A verified activity fills one segment. An activity that waits for verification fills one segment in a light colour.
- In the mode `Jogo`, with a weekly goal, the header text changes every 4 seconds. It shows the greeting and the date, then the progress message and its detail (see "Weekly progress message" below). When the featured challenge is active, a third text shows the race in the ranking (`proximo`, see below). A tap on the text shows the other text and stops the change. The change also stops while the pointer is on the text. Screen readers always get the greeting, the progress message and the race text. If the device asks for reduced motion, the text does not change: the header shows the greeting and the detail of the progress message. The screen does not have its own button "Registrar atividade": the navigation has it. The screen does not show the list of recent activities.
- The scene (`Cena`) is a rooftop plaza ("praça") of 360 by 400 px, seen from the front and from above at the same angle as the avatars. The back wall, the buildings and the floor are part of the image. The sky is transparent: the background of the app shows through it. The scene shows one `Avatar` for each active member, on a wide and low ellipse in the centre of the floor. An `Avatar` at the front hides a part of the `Avatar` behind it. The current user stands at the front (bottom). The other members follow in the order of joining.
- With 10 members, the ellipse has its full size. With fewer members, the ellipse becomes smaller and the members stand closer, with the same distance between neighbours. The ellipse always keeps a minimum height, so that the `Avatar` at the back stays visible above the `Avatar` at the front.
- The objects on the floor (the pull-up bar, the boxes and the planters) are separate images. The scene sorts them by their base, as it sorts the avatars: an `Avatar` behind an object is partly hidden by the object.
- The first names show during a card event for the members that take part in it. At other times, the scene does not show the names. A tap on any `Avatar`, the `Avatar` of the user included, opens the focus view (`Foco`, see below). The scene shows the `Avatar` from above, in 8 directions. A standing `Avatar` faces the centre of the ellipse. Thus the `Avatar` at the bottom shows its back. During an animation, the `Avatar` faces the direction of movement or the target.
- The `Avatar` is always 2 times larger. The number of members does not change its size. The `Enfeite` items stand on the floor at the same scale (see 3.3.6).
- The names of the members are in a layer above all the avatars. No avatar hides the name of another one.
- The members in the first 3 positions of the ranking of the featured challenge always show a medal below the `Avatar`: 🥇, 🥈 or 🥉. Members with the same position show the same medal (see 9.3). When the name shows, the medal is before the name. The medals show only when the featured challenge is active or ended, and only for a member with one or more verified activities in the challenge. The data comes from `classificacao` in `GET /api/grupos/{id}/resumo`. The screen reader name of the `Avatar` includes the position (for example "Ana, 1º lugar no desafio").
- In `GET /api/grupos/{id}/resumo`, `classificacao` has all the participants. Each item has `posicao`, `usuarioId`, `nomeExibicao`, `semanasCumpridas`, `sessoesVerificadas`, `sequenciaSemanas`, `segundosVerificados`, `atividadesVerificadas` and `semanasDisputadas` (see 9.3). There is no scoreboard in the plaza (ADR 0079): the ranking is on the group page.
- `proximo` in the same response is the race of the current user. It is null when the challenge is not active, when the user does not take part, when the user is alone, or when nobody has a verified activity. `tipo` is one of these:
  - `Lider`: the user is first and no other member has position 1. `quantidade` is the lead in verified days over the second member. It is 0 when the two members have the same number of verified days. Text: "Na liderança!" and "N dias de treino à frente de Ana." When `quantidade` is 0, the text is "Você está em 1º no desafio."
  - `EmpateLider`: the user and one or more other members have position 1. `nomeExibicao` is one of the other members. `quantidade` is 0. Text: "Empate no topo!" and "Você divide o 1º lugar com Ana."
  - `Treinos`: the member above has more verified days, or the same number of verified days. `quantidade` is the number of verified days that the user needs to pass that member (the difference plus 1, and at least 1). When the days are equal, one more day is enough, because the days decide first. The member above is the nearest member with a smaller position number; a member with the same position does not count. Text: "Faltam N dias de treino para passar Ana." Two workouts on the same day count as one day.
- On a screen narrower than the plaza (360 px), the whole plaza becomes smaller. On a wider screen, the whole plaza becomes larger with the content, to a maximum of 420 px, and the hand has the same width. The plaza never has a horizontal scroll.
- `GET /api/grupos/{id}/cena` returns the members and their pose: `{ "grupoId": "…", "membros": [{ "usuarioId": "…", "nomeExibicao": "…", "pose": "parado", "recebeCartas": true, "dormindoDesde": null }] }`. `recebeCartas` is true when the member is in the mode `Jogo`. `dormindoDesde` has a value only when the pose is `dormindo`. A user who is not a member gets 404 `GRUPO_NAO_ENCONTRADO`.
- The pose is `treinando` if the member has a live workout in this group (`EmAndamento`, see 7.1.2), or an activity of this group in the current week with the state `AguardandoFeedback` or `EmRevisao`. The week runs from Monday to Sunday in the time zone of the group.
- A member with a live workout has `treinoAoVivo` in the scene response: `atividadeId`, `tipo`, `startedAt`, `torcidas` (the number of cheers) and `torcidaPorMimEm` (the last cheer of the user who reads). The `Avatar` plays the animation of the type (ADR 0082): `musculacao`, `correr` for `Corrida`, `andar` for `Caminhada`, `ciclismo`, `natacao`, `futebol`, `volei`, `luta`, `yoga` and `calistenia`. `Esporte` and `Outro` play `treinando`. The timer page (`/grupos/{id}/treino`) uses the same animation. Above the head, a label shows "AO VIVO", the minutes and 📣 with the number of cheers. After 4 seconds, the label becomes only the red dot. A new cheer opens it again for 4 seconds. Members with a live workout stand side by side, after the user who reads (Treino junto).
- In the scene, a live workout also uses the place and the `Enfeite` of its type (ADR 0082). The `Enfeite` counts only when it is on the floor of the scene now (in the `vitrine` and placed, not only in the focus):
  - `Corrida`, `Caminhada` and `Ciclismo`: the `Avatar` goes around a track outside the ellipse. With the starting blocks, the `Avatar` first plays `largada` behind them. With the bicycle, the `Avatar` takes it: the bicycle leaves the floor during the workout. With the dog, the dog leaves its place and walks with the `Avatar`, a little behind it and outside the track.
  - `Musculacao` (dumbbell rack), `Natacao` (pool), `Yoga` (mat), `Luta` (punching bag) and `Volei` (net): the `Avatar` goes to the `Enfeite` and trains there. In the pool, the `Avatar` is in front of the pool, and the water of `natacao` is on the water of the pool. On the yoga mat, the mat unrolls fully when the `Avatar` arrives, and it stays open until the workout ends.
  - `Calistenia`: one member at a time does `barra` under the bar of the scene, for 20 seconds, in the order of `startedAt`. The others do `calistenia` in front of the bar, or on their parallettes: there, the `Avatar` looks to `sudoeste`, with the hands on the grips. A member alone does one turn on the bar and one on the floor.
  - 1 member of `Futebol` with the cones: the `Avatar` takes the ball of the cones and dribbles it in a zigzag between them (`correr`), with one cone on each side. At the end of the line, the `Avatar` juggles the ball (`futebol`) and dribbles back. During the workout, the cones show without their ball.
  - 2 or more members of `Futebol`: they pass a ball in turn (`chutar`). The ball is on the side the `Avatar` looks to: when the `Avatar` looks to the north, the ball is behind the body. 2 or more members of `Volei`: they pass a ball in an arc (`manchete`), on the two sides of the net if one of them has it on the floor.
  - `Esporte` with the mini goal: the `Avatar` kicks the ball into the goal, and the ball rolls back.
  - Without the `Enfeite`, the `Avatar` trains in its place. With reduced motion, during the focus, the arrival of a card and the daily entry, all `Avatar`s stay in their places. The "AO VIVO" label moves with the `Avatar`.
- The scene asks the server again each 30 seconds while the page is visible.
- In the focus view (`Foco`) of a colleague with a live workout, the chip "Ao vivo há N min" and the button "Torcer por Ana" show. If the workout records a route (7.1.3), `treinoAoVivo` also has `distanciaMetros`, and a chip with the distance shows. A tap opens a dialog with the map of the route, which the app gets again each 30 seconds. `POST /api/atividades/{id}/torcida` sends a cheer (`Torcida`). Each member can cheer one time each 10 minutes for each workout: else `429 TORCIDA_MUITO_CEDO`. The author cannot cheer: `403 TORCIDA_PROPRIA`. A workout that is not live: `409 TREINO_NAO_EM_ANDAMENTO`. A user that is not a member: `404 ATIVIDADE_NAO_ENCONTRADA`. The author gets the notification `Torcida`, only in the list. The feed shows a live workout with "treinando agora" and the button "Torcer".
- Otherwise, the pose is `comemorando` if the member met the goal of the current week of the featured challenge. Without a featured challenge, or if the week does not count for the member, the pose is not `comemorando`.
- Otherwise, the pose is `dormindo` if the member has no activity of this group that starts in the last 48 hours. Activities with the state `Rejeitada` or `Anulada` do not count. Pending activities count. A member that joined the group less than 48 hours ago is not `dormindo`. This rule applies with or without a challenge. `dormindoDesde` is the start of the last activity that counts, or the time of joining, if that time is later.
- In all other cases, the pose is `parado`. From time to time, a member that is `parado` stretches (`alongar`) or looks around (`olhar`). The moments are random and differ for each member. The animation stops when the page is hidden.
- A member that is `dormindo` sits on the floor with the head down. When the scene opens, the `Avatar` yawns and sits down (`adormecer`), then sleeps (`dormindo`). Letters "Z" go up from the head. From time to time, a dream bubble with a dumbbell and then a sneaker shows in place of the letters. The user also sees the own `Avatar` sleep. The app does not send a notification.
- If the device asks for reduced motion, the scene does not animate. Each pose shows one fixed frame. The frames of `treinando` and `comemorando` differ from the frame of `parado`. A member that is `dormindo` shows one fixed frame and one fixed letter "Z", with no dream bubble.
- Under the scene, a short note shows when the user has no weekly goal. Then the `Avatar` in the header has no ring and the header text does not change. The note says that the group has no challenge, or that the featured challenge did not start yet, or that the user has no goal this week.
- Weekly progress message. The `App` home and the `Jogo` header show the same message. It has a short title and a detail. `GET /api/grupos/{id}/resumo` gives `meuProgresso.diasRestantes`: the days until the week closes, including today (7 on Monday, 1 on Sunday). An activity counts one time each day at most. The app uses the first rule that applies:
  1. The user met the goal with verified activities: "Meta batida!".
  2. The goal is met if the pending activities are verified: "Meta no papo!".
  3. The week does not count for the user: "Começa segunda".
  4. The missing activities are more than the remaining days: "Fica pra próxima".
  5. Today is the last day: "Último dia!".
  6. The missing activities are equal to the remaining days: "Sem folga".
  7. The remaining days are one more than the missing activities: "Aperta o passo".
  8. The user has no activity and 6 or more days remain: "Semana nova".
  9. One activity is missing: "Falta só 1!".
  10. Other cases: "Faltam N", with "Ainda dá tempo!" in the detail.
- The scene uses the sheet that each member imported (see 3.3.5). A member without an imported sheet uses a default sheet from the app bundle.
- In the first line of the hand (`Mao`), on the right, a badge shows the Energy balance of the user: a lightning icon, the number and "EN" (see 3.3.3). A tap on the badge opens the shop. While the button "Arremessar" or "Escolher Rival" shows, the badge does not show.
- Help ("Como jogar"). At the left of the badge, a "?" button opens a dialog with the rules in 5 short lines and the button "Ver o passeio de novo". The tour has 3 steps: "Treinou, ganhou Energia", "Provoque um colega" and "Cumpriu, os dois ganham". Its buttons are "Próximo", "Pular" and "Bora jogar". The tour opens automatically the first time that the user opens the mode `Jogo` on a device. The common cookie `wx_tutorial_jogo` records that the user saw it. The "?" button does not show while the button "Arremessar" or "Escolher Rival" shows.
- When the user has fatigue, the fatigue label is a button at the left of the badge. A tap opens a dialog that tells how many activities give no Energy (no base and no bonus), that the weekly goal, the met cards and the group calls still give Energy, that the user cannot play challenge cards, that the group sees the low battery, and the charges for each cause.
- When the user opens the scene, the scene plays the card events that the user did not see yet, one at a time, at most 3:
  - A received card that does not wait for an answer now (for example, a card that expired before the user saw it): the sender walks to the centre (`andar`), throws the card (`arremessar`), the card flies to the user, the user catches it (`receber`) and the sender walks back. A received card that waits for an answer does not play here. It opens the incoming card screen (`Chegada`, below).
  - An answer to a card that the user sent: the recipient accepts (`aceitar`, the card jumps above the head and folds) or refuses (`recusar`, the card slides out).
  - A member that the user saw `dormindo` on an earlier visit, and that is not `dormindo` now: the `Avatar` wakes up and stands up (`levantar`), one time. All these members stand up together, as one event, before the other events. The cookie `wx_dormindo_<grupo>` keeps the members that the user saw `dormindo` (the first 8 characters of each identifier).
  - A member that is `dormindo` and must walk or do a standing animation in an event first stands up (`levantar`) and at the end sits down again (`adormecer`). A member that is `dormindo` and gets a card does `acordar` (a jump of surprise, seated) in place of `receber`.
  - A tap on the plaza skips the scene. After the scene, or after a skip, the events become seen (`POST /api/grupos/{id}/jogadas/vistas`). If the user leaves the page during the scene, the events stay new.
  - If the device asks for reduced motion, or the page is hidden, the scene does not play, and the events become seen at once. The list shows the final state.
- The plaza has its own light and life between the card events. These are not card events: they do not count in the limit of 3 and they do not mark events as seen.
  - Each `Avatar`, the pigeon and the ball have an oval shadow under the feet. A tap on an `Avatar` makes it jump a little while the menu or the focus view opens.
  - The light follows the hour of the device: dawn (5 h to 7 h) is light coral, day (7 h to 17 h) has no filter, dusk (17 h to 19 h) is violet to coral, and night (19 h to 5 h) is dark violet. The names of the members stay above the light.
  - Three lamps (one above the door in the back wall, two on the floor next to the front planters) turn on at dusk and at night. The light of the period colours only the plaza, not the transparent sky.
  - One ambient event at a time, every 12 to 25 seconds: a pigeon lands in a free part of the floor outside the ellipse, pecks, walks and flies away (not at night); two near members that are `parado` turn to each other and talk for 5 seconds; or a ball rolls in from the bottom edge to a member that is `parado`, who throws it back (`arremessar`). When a member is `dormindo`, the pigeon often lands next to that member, faces the member and takes a short step nearer.
  - On the first visit of the day, each `Avatar` comes to its place. No `Avatar` walks through a wall. The door in the back wall opens, and each member of the back half of the ellipse comes out of the door, one at a time: the `Avatar` steps out (`andar`) and runs (`correr`) to its place. The door then closes. Each member of the front half runs up from the bottom edge, which is open. In a group of 3 or fewer members, all members come out of the door. The card events start after this entry. A tap on the plaza skips the entry. The cookie `wx_entrada_praca` keeps the date of the last entry.
  - When the user changes the group with the group selector on the home screen, the other members of the old plaza run out quickly, through the door or down the bottom edge. The `Avatar` of the user stays, and the `Enfeite` items of the other members go out of view with them. During this exit, the application gets the new group, its summary and its plaza (it waits at most 1.5 seconds), so the new plaza opens without the loading screen and without "Carregando a praça…". Then the plaza of the new group opens and the other members of that group come in with the entry, also if the entry already played that day. The `Avatar` of the user walks (`andar`) from its old place to its place in the new group, and its `Enfeite` items show when it gets there. If the device asks for reduced motion, the plaza changes at once.
  - During a card event or the entry, ambient events stop and the pigeon flies away. If the device asks for reduced motion, there are no ambient events, no entry and no jump. The light and the lamps stay.
- Focus view (`Foco`). A tap on an `Avatar` opens it. The plaza does not open it during the entry.
  - The camera zooms in on the `Avatar` (about 2.2 times) in 450 ms. The `Avatar` turns step by step to `sul` and faces the user. The other avatars become dim. Ambient events and card events stop until the focus view closes.
  - A member that is `dormindo` does not turn and does not jump on the tap. The `Avatar` does `acordar` and then sleeps again. The panel shows "Dormindo há N dias" (N is 2 or more). When the user throws a card to this member, the member does `acordar` in place of `receber`. If the user or the target is `dormindo` and must walk or throw, that `Avatar` stands up first (`levantar`) and sits down again at the end (`adormecer`).
  - A panel at the bottom of the plaza shows the full name, the `Vitrine`, the progress of the week (`sessoesVerificadas`/`sessoesPorSemana`), the streak in weeks (the current streak, with the rule of 9.3), the total of activities and time and the `Rival` relation of the week ("Seu Rival da semana" or "Escolheu você como Rival"), and the day streak in all groups ("N dias seguidos", from 2 days; ADR 0104). The data comes from `GET /api/grupos/{id}/membros/{usuarioId}/perfil` and the rivals. The plays between the two users are on the table (`Mesa`) below the hand. The panel has a link to the page of the member.
  - The hand (`Mao`) moves up below the panel. The cards come in one at a time, in a fan. Only free challenge cards (`Provocacao`) can be played. Answer cards show the label "Resposta". For a member in the mode `App`, all cards are dimmed and the text says that the member does not receive cards. The hand also checks the plays of the group before the user throws: if a play from the user to the member is open, or if the user sent a card to the member in the last 24 hours, all cards are dimmed and the text gives the reason. The server checks all the limits again (see 3.3.4).
  - A tap on a card selects it: the card goes up, becomes larger and moves from side to side. The text shows the effect of the card. In the focus view, the full text shows above the button, and the button has the full width. To play the card, the user drags it up (more than 60 px, or fast) or taps "Arremessar". While the user drags the card, a ring pulses below the feet of the target. A tap on the selected card cancels the selection.
  - When the user plays a card, the panel goes down and the hand becomes invisible. The hand keeps its height. The camera moves to the `Avatar` of the user, which turns to the target and throws the card (`arremessar`). The request (`POST /api/grupos/{id}/jogadas`) starts at the same time. If the server did not answer at the release frame, the `Avatar` holds that frame. On success, the card spins and flies to the target, the camera follows it, the target catches it (`receber`), the camera shakes, the name of the card shows above the target and the device vibrates (if it can). A message shows "Carta entregue para …!". On error, the card falls, the `Avatar` does `recusar` and a message shows the error. The card stays in the hand.
  - The card "VS" is the first card of the hand when the user can choose the member as `Rival`. A tap selects it and shows the rules. To choose, the user drags it up or taps "Escolher Rival". The camera shows the two avatars, which step to the centre and face each other. On success, "VS" hits the screen and the two avatars do `provocar`. Then they walk back.
  - The "✕" button, the key Escape, the back button of the device and a tap on the floor of the plaza close the focus view. The URL keeps the target in `?foco=`. The camera zooms out and the `Avatar` turns back to the centre. A tap on another `Avatar` moves the focus to that `Avatar`.
  - Own focus view. A tap on the `Avatar` of the user opens the focus view on it, with the same camera, turn, panel and close actions. The panel shows no `Rival` relation and no text about cards. Its link is "Ver a minha página". The hand and the table do not show. In their place, the `Vitrine` editor shows "Sua Vitrine" and the count (for example "2/3"), a link "Trocar avatar" to `/perfil/avatar`, the 3 slots in order, the unlocked `Enfeite` items and all the locked `Enfeite` items. The locked items that are nearest to unlock come first. Each `Enfeite` is one line that tells how to get it (see 3.3.6).
  - Each unlocked `Enfeite` has a button at the end of its line. The button shows "+" or the number of the slot. A tap on "+" puts the `Enfeite` in the next free slot. A tap on the number, or a tap on the slot, removes it. When the 3 slots are full, the "+" buttons are dimmed. Each tap saves at once (`PUT /api/jogo/avatar/vitrine`), in order. The `Enfeite` items on the floor of the plaza change. If the save fails, the `Vitrine` goes back to its last state and the error shows. To change the order, the user removes items and puts them back.
  - When the focus view opens, the page scrolls so that the plaza is at the top of the screen and the hand is below it. On a screen of 390 × 844 px or larger, the plaza and the full hand fit without more scrolling.
  - Fusion (`Fusao`, see 3.3.4). When a `Provocacao` is selected in the focus view, each other `Provocacao` that the user can merge with it shows the label "Fundir". A tap on one of these cards merges the two cards: they move back, hit each other with a flash and pixel sparks (`fusao.png`), shake and stay together. The pair glows and shows the label "FUSÃO". The text shows the reward and the two goals (for example "FUSÃO · 90 EN: um mesmo treino de outro tipo e terminado até as 8h."). The button becomes "Jogar fusão". A tap on one card of the pair removes that card from the pair. When the user plays the pair, the two cards fly together, sparks show on the target and the text "FUSÃO!" shows above the target. A message shows "Fusão entregue para …!". Out of the focus view, the user selects only one card.
  - If the device asks for reduced motion, the camera moves at once, the `Avatar` turns at once, and the card does not fly. The cards of a fusion show together at once, with the label and without sparks. After a play, the target shows one frame of `receber` (of `acordar`, if the target is `dormindo`). "VS" shows without movement.
- Under the plaza, the hand (`Mao`) shows "Sua Mão" and the count (for example "2/5") in its first line. The hand is the same in the focus view and out of it. There is only one hand on the screen. On a screen of 390 × 844 px, the home screen shows the plaza and the full hand without scrolling.
  - Next step. Out of the focus view, with no card selected, the line tells the best action now, in this order: "Responda a carta de Ana até qui, 20h." (a received card waits for an answer), "Treine pra cumprir a carta de Ana: treino que não seja Ciclismo." (one accepted card) or "Você tem 3 cartas valendo. Veja na Mesa o que cada uma pede." (two or more accepted cards, ADR 0100), "Toque num colega pra jogar uma carta." (a free challenge card in the hand), "Você tem EN pra uma carta. Passe na Loja." (the balance pays the cheapest card) or "Treine pra ganhar EN e comprar cartas.". With an empty hand, the last two texts start with "Sua Mão está vazia.". When the hand is full and there is no other step, there is no line. If the user is the only member of the group, the line is "Sem colegas por aqui ainda. Convide amigos pra jogar cartas." and "Convide amigos" is a link to the invite page; a user who cannot invite sees no line. The title "Sua Mão" and the count ("2/5") stay in the row of the buttons. The line shows below that row, in the full width of the hand.
  - When there is something to tell, a short text shows in a line of its own below the title, in the full width of the hand: the name and the effect of the selected card, the preview of the play, the rules of "VS", that the member does not receive cards, or why the user cannot send a card now.
  - The small cards of the hand do not show the card name. When the user selects a card, the line starts with the name: "VARIEDADE · Um treino de outro tipo: não vale repetir o do último treino.". Out of the focus view, the line adds "Toque num colega.".
  - Preview. In the focus view, with a card selected, the line shows the goal that the target gets, the two rewards and the deadline: "Ana vai precisar de um treino que não seja Ciclismo. Se cumprir: Ana +35 EN, você +35 EN · até qui, 20h. Se não, você recebe +17 EN de volta." (a fusion ends with "você recebe +N EN de volta.", with half of the sum). The text uses the first name of the target and no pronoun. A fusion starts with "FUSÃO:". There is no confirmation step. The data comes from `GET /api/grupos/{id}/jogadas/previa` (see 3.3.4). While the preview loads, or if it fails, the line shows the effect of the card.
  - The selected card goes up over the first line. The hand does not keep empty space for it.
  - The cards are in a fan. A card in an open play is not in the hand. Its slot shows a dashed outline with the icon of the card. When the hand is not full, a "+" slot opens the shop.
  - Out of the focus view, a tap on a free `Provocacao` selects it. A ring pulses below each other member that gets cards and that the user can send a card to now. The other members are dimmed. A tap on one of these members opens the focus view with the card selected. A tap on the floor or on the selected card cancels the selection.
  - If the device asks for reduced motion, the cards come in at once and the rings do not pulse.
- Below the cards, the table (`Mesa`) shows the plays of the user in the group (see 3.3.4) in one row of small cards. The row scrolls to the side. The label "Na mesa" is at the left of the row. In the focus view, the table shows only the plays between the user and the target, with the label "Entre vocês". When there are no plays to show, the table shows "Nada na mesa ainda. As cartas que você jogar ou receber aparecem aqui.". In the focus view, an empty table does not show.
  - Each small card shows the icon of the card, a ring with the part of the deadline that remains, the name of the other user and one line of text. A received play that waits for an answer shows "Responda até qui, 20h". An accepted play shows what is missing and the last day: "Falta: treino que não seja Ciclismo · até qui". The other plays show the state label. For the sender, a play that is `Recusada`, `Falhou` or `Expirada` shows the chip "+N EN de volta". A deadline at midnight shows as the end of the day before ("fim de dom"). Plays that wait for an answer from the user are first and pulse. Closed plays are last and dimmed.
  - A small card of a fusion shows the two icons. Its dialog shows the two card names, the label "FUSÃO", the two goals in one sentence and the text "Tudo ou nada: os dois objetivos valem no mesmo treino.".
  - A tap on a small card opens a dialog with the card, the goal, the deadline, the state label and the answer card that the recipient used. A play that `DesafioDuplo` created shows "devolveu o desafio". A received card that waits for an answer shows the answer panel (below). For the sender, a play that is `Recusada`, `Falhou` or `Expirada` shows the chip "+N EN de volta" and "A carta não volta para a Mão, mas metade do preço voltou pra você em EN." (ADR 0087). A play that `DesafioDuplo` created shows no refund.
- Answer panel. The incoming card screen and the table use the same panel (ADR 0076):
  - A hint. If an activity that the user did after the card arrived already meets the goal (`jaCumpre`), the hint is "Seu treino já cumpre esta carta. Aceite e ganhe!". If not, the hint is "Vale o próximo treino depois do aceite. Já treinou depois que a carta chegou? Se cumprir, vale também.".
  - The answer cards of the hand, above the buttons (ADR 0093). The label is "Suas Respostas". Each card shows its picture and name. The card that works against this play is first and has the label "Serve aqui!": `Contraproposta` against `VoceVaiDe`, and `MudancaDePlanos` when an equivalent goal exists. A card that does not work is dimmed and shows the reason: "Já é um desafio devolvido", "Não vale em fusão", "Sem objetivo do mesmo nível" or "Só contra VOCÊ VAI DE…". A tap on a card selects it and shows its effect, what it needs ("Trocar por" for `MudancaDePlanos`, "Você vai de…" for `Contraproposta`, "{nome} vai de…" for `DesafioDuplo` against `VoceVaiDe`) and the button "Aceitar com …". If the hand has no answer cards, the panel shows "Sem Respostas na mão · elas ficam na Loja pra próxima". The user cannot buy a card in this panel.
  - The button "Aceitar · +N EN" (N is the reward of the recipient). When an answer card is selected, the button is "Aceitar sem Resposta · +N EN", with less emphasis.
  - The button "Recusar · FADIGA: 3 treinos sem EN". When the user has fatigue, it is "Recusar · FADIGA +1: N treinos sem EN", or "Recusar · FADIGA já no máximo (5)". One tap refuses. There is no confirmation dialog. The line below says "Recusando, quem enviou recebe tudo de volta (+N EN) e ganha uma revanche. E você fica sem jogar Provocações até recarregar." (for a play from `DesafioDuplo`: "Recusando, o desafio devolvido acaba.").
  - If the card expired or got an answer on another device, the panel shows "Essa carta expirou ou já foi respondida.".
- Incoming card screen (`Chegada`, ADR 0076). When a challenge card waits for an answer from the user, in any group, the user answers it before all other actions:
  - The application gets the list from `GET /api/jogadas/pendentes` when it opens and when the user comes back to it. It does not poll. If the list is not available (error or no network), nothing blocks.
  - On each screen of the application, in the mode `Jogo` and in the mode `App`, the application opens `/grupos/{id}/inicio?chegada={jogadaId}` for the oldest card. This screen has no tab bar, no side menu and no group selector. It shows the plaza of the group of the card.
  - Exception: when the user comes back to the application and the activity form (or the Movr import) is open, the application does not leave the form. The server refuses the activity (see 4), except a live workout (see below), and the form shows the button "Responder a carta". This button opens the incoming card screen and comes back to the form after the answer. The form keeps the data that the user typed on the device.
  - The plaza does not play the entry. The camera of the focus view moves to the sender (about 2 times). The sender turns to the user and throws the card (`arremessar`). The card flies to the user and the camera follows it (about 2.2 times). The user catches the card (`receber`). The camera shakes, the name of the card shows above the user ("FUSÃO!" with sparks for a fusion) and the device vibrates (if it can). The other members are dim. Ambient events and card events stop.
  - If the sender or the user is `dormindo`, the sender stands up (`levantar`) before the throw and sits down (`adormecer`) after it, and the user does `acordar` in place of `receber`. If the sender is not in the plaza, the card comes from the door.
  - A tap on the plaza skips the scene and shows the answer at once. If the device asks for reduced motion, the camera moves at once and the user shows one frame of `receber`.
  - Before the answer, the panel has the button "Responder depois do treino", with the note "Dá pra começar um treino ao vivo agora: ele não faz a carta falhar. O prazo não muda.". A tap on it suspends the Chegada for all pending cards for up to 6 hours (cookie `wx_chegada_adiada`). A new card brings the Chegada back. While the Chegada is suspended, the server allows a live workout (`POST /api/grupos/{id}/atividades/em-andamento`), but still refuses a normal activity with `CARTA_SEM_RESPOSTA`. When the live workout ends, or the user goes to answer, the Chegada returns. A live workout that started before the acceptance counts if it meets the goal, and it never causes a failure (ADR 0076). The deadline does not change (ADR 0086).
  - Then the card grows into the answer panel, below the plaza, in place of the hand. The title is "Ana te provocou!" (or "Ana devolveu o desafio!"). The panel shows the card, the goal and the deadline, and the answer panel. The panel has no close button.
  - After the answer, the `Avatar` of the user does `aceitar` (the card jumps and folds) or `recusar` (the card slides out). After an acceptance, the panel shows "Carta aceita", "Bora treinar! Agora é cumprir:", the card with its objective and time limit, and the buttons "Registrar treino" and "Depois".
  - Live workout at arrival (ADR 0096). If the user has a live workout in the group of the card, and the workout started before the card arrived, the panel shows "Seu treino ao vivo de {tipo} já vale pra essa carta: se ele cumprir, ela é sua." The note below "Responder depois do treino" becomes "O treino que você já começou não faz a carta falhar. O prazo não muda.". After an acceptance that does not meet the goal yet, the panel shows "Seu treino ao vivo de {tipo} vale pra carta de {nome}. Termine cumprindo o objetivo e ela é sua." and only the button "Continuar treino", which goes back to the previous screen. If an activity already meets the goal, it shows "Carta cumprida!" and the button "Continuar". After a refusal, it shows "Carta recusada", the fatigue message and the button "Entendi".
  - After the answer, the screen scrolls up to the plaza for the animation of the answer, and then scrolls down to show the result panel and its buttons. If the device asks for reduced motion, the screen goes to the result at once.
  - If more cards wait for an answer (ADR 0100), the answer panel shows the label "+N na fila" at the right of the title. After the answer, the result panel shows "Falta mais 1 carta pra responder." (or "Faltam mais N cartas pra responder.") and only the button "Próxima carta", which opens the next card. The cards open one at a time, the oldest card first. After the last card, "Registrar treino" opens the activity form of the group of the card, or goes back to the form that was open. The other buttons go back to the screen that the user opened, or to the home screen of the group.

### 3.3.3. Energy (`Energia`)

- Energy (EN) is the currency of the game. Each user has one balance for all groups. All users get Energy, also in the mode `App`.
- The server calculates the Energy at each read. There is no wallet table. Energy that the user earned never decreases, with one exception: an administrator corrects the duration of an activity (see 7.7). Fatigue (`Fadiga`, below) does not decrease it. A second exception: a pending activity is rejected, a rest day (`Descanso`) then covers a different day, and a day streak that already paid becomes shorter (ADR 0104).
- The balance is the earned Energy minus the prices of all the cards and rest days (`Descanso`) that the user bought (see 3.3.4 and 3.3.10).
- `GET /api/jogo/energia` returns the balance of the current user and the Energy for each source: `{ "saldo": 73, "detalhamento": { "atividades": 30, "bonus": 23, "metas": 20, "sequencias": 0, "desafios": 0, "jogadas": 0, "devolucoes": 0, "rivais": 0, "fadiga": 0, "despertador": 0, "convocacoes": 0, "diasSeguidos": 0 }, "fadigaRestante": 0 }`. `diasSeguidos` is the Energy from the day streak milestones. `convocacoes` is the Energy from group calls (see 3.3.9). `devolucoes` is the Energy that the senders get back from plays that did not complete (see the sources below). `despertador` is the Energy from the wake-up bonus (see 3.3.8). `fadiga` is the Energy that fatigue removed, as zero or a negative number. `fadigaRestante` is the number of next verified days with fatigue (0 to 5). A user without a session gets 401.
- Sources of Energy:
  - Each day with a `Verificada` activity gives 10 EN, in each group. More activities on the same day do not give more. Activities that started before 2026-11-09 give 10 EN each.
  - A week with the goal met gives 20 EN. It counts one time for each user and week, also if the user met the goal in more than one group.
  - The best streak in one challenge gives 25 EN at 4 weeks, 50 EN at 8 weeks and 100 EN at 12 weeks. Each milestone counts one time for each user. The streaks of different challenges do not add.
  - A challenge that is `Encerrado`, with all the weeks that counted for the user met, gives 75 EN, one time for each challenge.
  - The best day streak ("dias seguidos") gives 15 EN at 7 days, 30 EN at 14 days and 60 EN at 30 days (ADR 0104). Only days with a `Verificada` activity count, in all groups. Rest days (`Descanso`) connect the days. Each milestone counts one time for each user.
- A challenge that is `Cancelado` after it starts counts up to the day of the cancellation, in the time zone of the group (ADR 0088). The weeks that met the goal with verified activities up to that day keep their Energy. This includes the current week, if it already met the goal. The streak milestones count these weeks too. Activities after the cancellation do not count for this challenge. A cancelled challenge never gives the 75 EN of a completed challenge. A challenge cancelled before it starts gives no Energy. A week of a cancelled challenge pays only if it does not overlap a week that already paid. Two weeks overlap when they start less than 7 days apart.
  - A completed card play (`Jogada`) gives the price of the card to the recipient and the same price to the sender (ADR 0074). This rule also applies to plays that were completed before the change. If the recipient accepted with `Aposta`, the recipient gets 2 × the price.
  - A completed fusion (`Fusao`, see 3.3.4) gives the recipient the sum of the two prices plus 20% of the sum, rounded down. The sender gets the sum, without the 20%. With `Aposta`, the recipient gets 2 × the sum plus 20% of the sum.
- A play that is `Falhou` or `Expirada` gives the sender half of the price back, rounded down. In a fusion, the sender gets half of the sum. A play that is `Recusada` gives the sender all of the price back, or all of the sum in a fusion (ADR 0089). A play returned by `DesafioDuplo` gives nothing back, because the sender of the return did not buy the card. This applies to all plays since 2026-11-19 10:00 (UTC−3) (ADR 0087). Examples: `Mais10Min` 30 → 15; `Mais20Min` 45 → 22; `Variedade` 35 → 17; `FimDeSemana` 35 → 17; `AntesDas8` 40 → 20; `DepoisDas18` 40 → 20. `Aposta` also gives half, with no special case. A `Concluida` play does not change: the sender gets 1 × the price.
  - A win against the weekly rival (`Rival`) gives 15 EN to the user who chose the rival (see 3.3.7). Each group counts separately.
  - The wake-up bonus (Despertador) gives 5 EN to a user who poked (`Cutucada`) a member that then trains again (see 3.3.8).
  - A group call (`Convocacao`, see 3.3.9) gives 30 EN to each guest who meets it, and gives the price of the card back to the host in parts.
  - Activities in groups that the user left continue to count.
- Bonus for each activity, at most 10 EN for each activity:
  - First activity of the week: 3 EN.
  - First activity on a day: 3 EN.
  - A type of activity that is new in the week: 5 EN. The type of the first activity of the week does not get this bonus.
  - Start before 06:00: 5 EN. Start from 06:00 to 08:00: 3 EN. This bonus counts one time for each user and day.
  - Saturday or Sunday: 3 EN. This bonus counts one time for each user and day.
  - Live workout (`ao_vivo`, see 7.1.2): 3 EN.
  - Live partnership (`Parceria`): 3 EN when the live workout and the live workout of a different member of the same group, that is `Verificada`, occur together for 15 minutes or more.
- The bonus rules use all the activities of the user that are not `Rejeitada`, from all groups, in the order of registration (`created_at`). Only `Verificada` activities get the bonus. A pending activity keeps its position. If a reviewer rejects it, the next activity can get the bonus.
- Days and weeks use the time zone of the group of each activity. A week runs from Monday to Sunday.
- Fatigue (`Fadiga`):
  - A guest of a group call gets fatigue as for a received challenge card (see 3.3.9). The host does not get fatigue from the host's own group call.
  - The recipient of a challenge card gets fatigue when the play becomes `Recusada`, `Expirada` or `Falhou`. This includes a refusal, a card that expires without an answer, an accepted card with no activity before the deadline, and an accepted card whose next activity did not meet the goal (ADR 0075). The sender never gets fatigue.
  - With fatigue, each of the next days with a `Verificada` activity, in each group, gives no Energy from activities (ADR 0095). The day does not give the 10 EN base, and the activities of that day in that group do not give a bonus. These activities keep their position for the bonus rules, so another activity does not get their bonus. Each day uses one charge. When no charge remains, the fatigue stops.
  - A day that is verified before `Fadiga.InicioRegras3` (2026-12-05) keeps the old rule: it gives 5 EN, not 10 EN, and it keeps its bonus.
  - Charges (ADR 0089): a refusal gives 3. A card that expires without an answer gives 3. An accepted card that the user does not meet (`Falhou`, or `Expirada` after the accept) gives 2.
  - A day counts only if the server verified its first activity after the refusal, the deadline or the failure. A failure occurs when the user records the next activity, or, for `Mais10Min` and `Mais20Min`, at the end of its day. A day that an administrator cancels (`Anulada`) after verification uses its charge and gives no Energy.
  - A refusal when the user has fatigue adds 1 charge, to a maximum of 5. A failure or an expiry when the user has fatigue does not change it. Fatigue does not expire with time.
  - When the user meets a received challenge card (`Concluida`), the user loses 1 charge. The time is the first `verified_at` of the activities that count for the play. Without fatigue, nothing changes.
  - With fatigue, the user cannot play a challenge card or a fusion: `POST /api/grupos/{id}/jogadas` returns 409 `FADIGA_ATIVA` ("Quem não aguenta, não provoca: faltam N treinos pra recarregar."). Answer cards and the shop stay available. The hand shows "Sem gás: quem não aguenta, não provoca. Faltam N treinos pra recarregar." and the cards cannot be played.
  - Events before 2026-11-24 00:00 (UTC−3) (`Fadiga.InicioRegras2`) use the old rule: 3 charges for all, no addition and no charge loss for a met card.
  - Fatigue changes only the base and the bonus of the days with fatigue. It does not change the weekly goal, the streaks, the challenges, the card rewards, the rival, the official progress, the ranking or the statistics.
  - Refusals and expiries before 2026-11-13 do not count.
  - In the game screen, a label "FADIGA" with a low battery icon and the number of days that remain shows next to the balance. When the number changes, the game screen shows a message: "⚡ Recarregando · FADIGA: N treinos restantes", "⚡ Recarregado! Seus treinos voltaram a render EN normalmente." or "FADIGA: agora são N treinos sem EN.". A cookie (`wx_fadiga`) keeps the last number that the user saw.
  - All members of the group see the fatigue of other members (ADR 0089). `GET /api/grupos/{id}/cena` returns `fadiga` for each member in the mode `Jogo`: `{ "restantes": 2, "motivo": "Recusa", "carta": "+20 MIN", "remetenteNome": "Ana" }`, or `null`. `motivo` is `Recusa`, `Falha` or `Expiracao`. `carta` and `remetenteNome` are `null` when the play is from a different group.
  - In the plaza, a member with fatigue shows the low battery icon and the number of charges next to the name. The `Avatar` has less color and moves more slowly, and a sweat drop 💧 falls from time to time. These do not show during a live workout or a scene. When a charge goes, the battery blinks. When the last charge goes, "⚡" shows for a short time. With reduced motion, nothing blinks or falls.
  - In the plaza, a member with a day streak of 3 days or more shows a fire icon and the number next to the name (ADR 0104). Fatigue has priority: a member with fatigue shows the battery and not the fire. The scene returns `diasSeguidos` for each member: only the number, in all groups.
  - In the focus view (`Foco`), the panel shows "Sem gás · N treinos pra recarregar" and the reason: "Recusou {carta} de {nome}", "Não cumpriu {carta} de {nome}" or "Deixou {carta} de {nome} vencer". Without the card, it shows "Recusou uma carta", "Não cumpriu uma carta" or "Deixou uma carta vencer".
- The Profile page shows the section "Energia" with the balance and the Energy for each source. With fatigue, it also shows the label "FADIGA" and the line "FADIGA (treinos sem EN)". The line for the wake-up bonus is "Colegas acordados com a Cutucada". It shows the section only in the mode `Jogo`.
- Energy does not change the ranking. There is no Energy ranking.

### 3.3.4. Cards (`Carta`, `Loja`, `Mao`, `Jogada`)

- The user buys cards with Energy in the shop (`Loja`). The shop sells 13 cards: 6 challenge cards (`Provocacao`), 5 answer cards (`Resposta`) and 2 group cards (`Global`, see 3.3.9). With the `TodoMundo` flag off, the shop does not show `TodoMundo`. Challenge cards:

  | Code name | Name | Price | Goal for the recipient |
  |---|---|---:|---|
  | `Mais10Min` | +10 MIN | 30 | Activities on one day that fill the target. The target of an activity is the minimum duration of its type in the active challenge + 10 minutes (see below). |
  | `Mais20Min` | +20 MIN | 45 | Activities on one day that fill the target. The target of an activity is the minimum duration of its type in the active challenge + 20 minutes. |
  | `Variedade` | VARIEDADE | 35 | One activity of a type that is different from the type of the reference activity of the recipient in the group (see below). |
  | `FimDeSemana` | FIM DE SEMANA | 35 | One activity that starts on Saturday or Sunday. |
  | `AntesDas8` | ANTES DAS 8 | 40 | One activity that ends at 08:00 or earlier, on the day when it starts (ADR 0075). |
  | `DepoisDas18` | DEPOIS DAS 18 | 40 | One activity that starts at 18:00 or later and ends by 24:00, on the day when it starts (ADR 0102). |
  | `VoceVaiDe` | VOCÊ VAI DE… | 50 | One activity of the type that the sender selects (ADR 0093). |

- Only the next activity after the recipient accepts can meet the goal (ADR 0075). For `Mais10Min` and `Mais20Min`, the activities on the day of that next activity add up. An activity that starts after the card arrives and before the acceptance can also meet the goal, but it never causes a failure (ADR 0076). The same applies to a live workout that is in progress when the card arrives and ends after it (ADR 0096).

- Answer cards. The recipient uses one answer card when they accept a challenge card. The answer card is spent when the user uses it:

  | Code name | Name | Price | Effect |
  |---|---|---:|---|
  | `DesafioDuplo` | DESAFIO DUPLO | 40 | Accepts the play and sends the same goal back to the sender, as a new play. |
  | `Aposta` | APOSTA | 25 | Accepts the play. If the play becomes `Concluida`, the reward of the recipient is 2 × the price. |
  | `PrazoExtra` | PRAZO EXTRA | 20 | Accepts the play and adds 24 hours to the deadline. |
  | `MudancaDePlanos` | MUDANÇA DE PLANOS | 25 | Accepts the play and changes the goal to an equivalent goal that the recipient selects. |
  | `Contraproposta` | CONTRAPROPOSTA | 20 | Accepts a play with `VoceVaiDe` and changes the selected type to a different type that the recipient selects (ADR 0093). |

- `GET /api/jogo/loja` returns the balance, the cards for sale, the hand (`Mao`) and the types that a user can select for `VoceVaiDe` and `Contraproposta` (`tiposEscolhiveis`): `{ "saldo": 80, "limiteMao": 5, "catalogo": [ … ], "mao": [{ "id": "…", "codigo": "Variedade", "nome": "VARIEDADE", "tipo": "Provocacao", "preco": 35, "efeito": "…" }], "tiposEscolhiveis": ["Musculacao", …] }`.
- `POST /api/jogo/cartas` with `{ "codigo": "Variedade" }` buys a card and returns 201 with the card. Errors: `CARTA_INVALIDA` (400, the card does not exist), `SALDO_INSUFICIENTE` (409), `MAO_CHEIA` (409).
- The hand has at most 5 cards. The limit counts the cards that are not spent. A challenge card leaves the hand when the user plays it (ADR 0074), and its place is free immediately. The card keeps the price that the user paid.
- The user plays a challenge card from the hand to another member of the same group: `POST /api/grupos/{id}/jogadas` with `{ "cartaId": "…", "destinatarioId": "…" }`. The response is 201 with `{ "id": "…", "expiraEm": "…" }`. The recipient gets the notification `CartaRecebida`.
- The sender and the recipient must be in the mode `Jogo`. Errors: `MODO_JOGO_NECESSARIO`, `DESTINATARIO_FORA_DO_JOGO`, `DESTINATARIO_INVALIDO` (the recipient is the sender or is not a member), `CARTA_NAO_ENCONTRADA` (also for a card that the user already played), `SEM_DESAFIO_ATIVO` (`Mais10Min` and `Mais20Min` need an active challenge).
- Limits (409): 1 active play from the sender to the same recipient (`JOGADA_ATIVA_COM_PESSOA`) and 1 new play to the same person in 24 hours (`JOGADA_RECENTE`). An active play is `Enviada` or `Aceita`. There is no limit on the total number of active sent plays or active received plays (ADR 0100): a user can have one open card to each other member, and one open card from each other member.
- Revenge (`Revanche`, ADR 0089): when the last play from the sender to a person is `Recusada` (from 2026-11-24), the sender can send a new play to that person before 24 hours. This occurs one time: the new play becomes the last play. In the focus view, the hand shows "{nome} recusou a sua carta. Revanche liberada: dá pra mandar outra agora!".
- The limit for two persons counts each direction separately. A recipient can play a card of their hand to the sender while the first play is open. A play in the opposite direction does not use the slot.
- The target duration (`Mais10Min`, `Mais20Min`) and the type to avoid (`Variedade`) are fixed when the user plays the card.
- Target for each type (ADR 0097). A play with `Mais10Min` or `Mais20Min` keeps the active challenge (`jogadas.desafio_id`). The minimum of a type is the minimum of the type goal (`MetaPorTipo`) that includes the type. If no type goal includes the type, it is the minimum duration of the challenge. The target of an activity is the minimum of its type + the minutes of the card.
  - Each activity fills `duracao_segundos / target of its type` of the day. The day meets the goal when the parts add up to 1 (rounded to 9 decimal places). Example with 60 minutes for the challenge and 30 minutes for `Yoga`, for `Mais20Min`: 50 minutes of `Yoga` meet the goal. 25 minutes of `Yoga` + 40 minutes of `Musculacao` also meet the goal.
  - A type with a minimum that is larger than the minimum of the challenge has a larger target. Example: 90 minutes for `Ciclismo` gives a target of 100 minutes for `Mais10Min`.
  - In a fusion, one activity must have a duration of at least the target of its type.
  - `duracaoAlvoSegundos` is the target of the types that have no type goal. `alvosPorTipo` has one item for each type goal of the challenge: `[{ "nome": null, "tipos": ["Yoga"], "duracaoAlvoSegundos": 3000 }]`. The plays and the preview return `alvosPorTipo`. It is empty when the challenge has no type goals or the play has no challenge.
  - The goal shows as "Somar 1h 20min ou mais num mesmo dia (Yoga: 50 min)". In a fusion: "Um mesmo treino de 1h 20min ou mais (Yoga: 50 min) e …". In a fusion with `VoceVaiDe`, the goal shows only the target of the selected type.
  - In the activity form and at the start of a live workout, the message uses the target of the type of the activity: "até o fim desse dia, os treinos precisam somar 50 min de Yoga".
  - `DesafioDuplo` copies the challenge to the new play. `MudancaDePlanos` keeps the active challenge when the new goal is `Mais10Min` or `Mais20Min`.
  - A play without a challenge (`desafio_id` is null) uses one target for all types: `duracaoAlvoSegundos`. When the system installed this rule, the open plays whose recipient had no activity after the play got the challenge. The other open plays use one target.
- `VoceVaiDe` (ADR 0093). The request adds `"tipoAtividade": "Natacao"`. The type is one of all the activity types, but not `Outro` and not `Esporte`. A play with `VoceVaiDe` without a type, with a type that is not on the list, or another card with a type, gives `DADOS_INVALIDOS` (400). The goal is that the next activity is of that type. All activities are in the window of the card. The deadline is 48 hours. If the next activity is of a different type, the play is `Falhou`. `VoceVaiDe` has no equivalent goal for `MudancaDePlanos`.
- In the focus view, when the user plays `VoceVaiDe` (or a fusion with it), the dialog "VOCÊ VAI DE…" opens. It shows "{nome} vai de…", a grid of types and the preview. The button is "Escolha o treino" until the user selects a type, and then "Arremessar" (or "Jogar fusão"). The goal shows as "Um treino de Natação".
- Preview: `GET /api/grupos/{id}/jogadas/previa?destinatarioId=…&cartaId=…` (and `&cartaFusaoId=…` for a fusion) returns what a play would fix now: `{ "duracaoAlvoSegundos": null, "tipoEvitar": "Ciclismo", "expiraEm": "…", "recompensaDestinatario": 35, "recompensaRemetente": 35, "alvosPorTipo": [] }`. The preview uses the same rules as the play and writes no data. It checks the group, the recipient and the cards (`GRUPO_NAO_ENCONTRADO`, `DESTINATARIO_INVALIDO`, `CARTA_NAO_ENCONTRADA`, `CARTA_INVALIDA`, `FUSAO_INVALIDA`, `SEM_DESAFIO_ATIVO`). It does not check the limits of plays or the mode `Jogo`. If the recipient records an activity between the preview and the play, the play can fix a different type.
- The text of each card (`efeito`) is short: for example "Um treino de outro tipo: não vale repetir o do último treino." for `Variedade` and "Você aceita valendo o dobro. Se não cumprir, a APOSTA se perde." for `Aposta`.
- The reference activity of `Variedade` is the activity of the recipient in the group with the latest start time that obeys one of these conditions: the activity is `Verificada`; or the sender gave `Kudos` to the activity and the activity is not `Rejeitada` or `Anulada`. If there is no reference activity, each type is permitted.
- Fusion (`Fusao`). The user can play two challenge cards in one play. The request adds `"cartaFusaoId": "…"`, the second card of the hand.
  - The two cards must be challenge cards with different code names. `VoceVaiDe` and `Variedade` cannot make a fusion. `AntesDas8` and `DepoisDas18` cannot make a fusion, because no activity is in both windows (ADR 0102). If not, the error is `FUSAO_INVALIDA` (400). The other errors are the same as for one card: `CARTA_NAO_ENCONTRADA`, `SEM_DESAFIO_ATIVO`.
  - One activity must meet the two goals. Two activities that each meet one goal do not complete the play. This activity is the next activity after the recipient accepts.
  - In a fusion, the duration of `Mais10Min` and `Mais20Min` is the duration of that one activity. The activities of the day do not add up. `Mais10Min` with `Mais20Min` needs the minimum duration of the active challenge + 30 minutes.
  - The deadline is the later of the deadlines of the two cards.
  - The fusion uses one play slot in the limits.
  - The reward of the recipient is the sum of the two prices plus 20% of the sum, rounded down. The sender gets the sum, without the 20%. Example: `Variedade` (35) and `AntesDas8` (40) give 90 EN and 75 EN.
  - If the recipient meets only one goal, the play is not complete. A fusion that is `Recusada`, `Expirada` or `Falhou` gives fatigue to the recipient. The sender loses the two cards for all results (ADR 0074). If the play is `Falhou` or `Expirada`, the sender gets half of the sum back (ADR 0087). If the play is `Recusada`, the sender gets all of the sum back (ADR 0089).
  - Answer cards: `PrazoExtra` adds 24 hours. `Aposta` doubles the sum of the prices but not the 20% (165 EN in the example). `DesafioDuplo` sends the two cards and the two goals back to the sender. `MudancaDePlanos` is not permitted (`CARTA_INVALIDA`, 400). `Contraproposta` changes only the type of `VoceVaiDe` and keeps the other card.
- Deadline, in the time zone of the group: 48 hours after the play. `FimDeSemana`: the end of the next Sunday (a play on a Sunday ends on the next Sunday). `AntesDas8`: 08:00 on the second day after the play. `DepoisDas18`: 24:00 at the end of the second day after the play, so there are always two full evenings.
- The recipient answers with `PUT /api/jogadas/{id}/resposta` and `{ "resposta": "Aceita" }` or `{ "resposta": "Recusada" }`. The answer is free, but a refusal gives fatigue to the recipient (see 3.3.3). After a refusal, the app shows "FADIGA! Seus próximos 3 treinos não rendem EN, e você fica sem jogar Provocações até recarregar.". If the user already has fatigue, it shows "Carta recusada. FADIGA: agora são N treinos sem EN." instead. Only the recipient can answer, and only before the deadline. Errors: `JOGADA_NAO_ENCONTRADA` (404), `JOGADA_ENCERRADA` (409). The sender gets the notification `CartaAceita` or `CartaRecusada`. The answer also sets `vista_em` (the card is seen) and marks the notification `CartaRecebida` of this card as read. If an activity already meets the goal and is `Verificada`, the acceptance completes the play at once, and the sender gets the notification `JogadaConcluida`.
- `GET /api/jogadas/pendentes` returns the received plays of the current user that wait for an answer, in all groups where the user is a member, the oldest first: `{ "jogadas": [{ "id": "…", "grupoId": "…", "enviadaEm": "…", "expiraEm": "…" }] }`. A user without a session gets 401.
- To accept with an answer card, the recipient adds `"cartaRespostaId": "…"`. With `MudancaDePlanos`, the recipient also adds `"objetivo": "FimDeSemana"`. Only one answer card for each play. A refusal cannot use a card (`DADOS_INVALIDOS`, 400). Errors: `CARTA_NAO_ENCONTRADA` (404, the card is not in the hand of the recipient or is spent), `CARTA_INVALIDA` (400, the card is not an answer card, or `objetivo` without `MudancaDePlanos`), `OBJETIVO_INVALIDO` (400), `SEM_DESAFIO_ATIVO` (409), `DESAFIO_DUPLO_INVALIDO` (409), `DESTINATARIO_FORA_DO_JOGO` (409, the sender is not in the mode `Jogo`), `REMETENTE_FORA_DO_GRUPO` (409).
- `MudancaDePlanos` changes the goal only in the same price range: `Mais10Min`, `Variedade` and `FimDeSemana` are equivalent; `Mais20Min`, `AntesDas8` and `DepoisDas18` are equivalent. `Mais10Min` and `Mais20Min` need an active challenge. The target duration and the type to avoid of the new goal are fixed when the recipient accepts. For `Variedade`, the reference activity is the last activity of the recipient in the group that is not `Rejeitada` or `Anulada`. The new deadline is the later of the current deadline and the deadline of the new goal from the time of the play. The rewards use the price of the challenge card.
- `Contraproposta` (ADR 0093) needs `"tipoAtividade": "Yoga"`. The play must have `VoceVaiDe`; if not, the error is `CARTA_INVALIDA` (400). A missing type, the same type or a type that is not on the list gives `OBJETIVO_INVALIDO` (400). The reward and the deadline do not change.
- With `VoceVaiDe`, `DesafioDuplo` needs `"tipoAtividade"`: the recipient selects the type for the new play to the sender. The first play keeps its type. For other cards, `DesafioDuplo` with a type gives `DADOS_INVALIDOS` (400).
- `DesafioDuplo` creates a new play from the recipient to the sender, with the same challenge card and goal. The target duration is the same. The type to avoid of `Variedade` comes from the reference activity of the sender in the group. In this case, the `Kudos` of the recipient counts. The deadline starts when the recipient accepts. The limits of plays do not apply. The sender gets the notification `CartaRecebida`. A play that `DesafioDuplo` created cannot get one more `DesafioDuplo`. The new play does not spend the challenge card of the sender.
- The server calculates the state of a play at each read:

  | State | Condition |
  |---|---|
  | `Enviada` | No answer, before the deadline. |
  | `Recusada` | The recipient refused. |
  | `Aceita` | Accepted, no activity that counts yet. |
  | `AguardandoVerificacao` | Accepted, an activity that counts is not `Verificada` yet. |
  | `Concluida` | Accepted, an activity that counts is `Verificada`. |
  | `Expirada` | No answer before the deadline, or accepted with no activity that counts before the deadline. |
  | `Falhou` | Accepted, and the next activity did not meet the goal (ADR 0075). |

- The window: the activities of the recipient in the group of the play that are not `Rejeitada` or `Anulada` and that start between the time of the play (`enviada_em`) and the deadline.
- The card window (ADR 0086): only an activity in the window of the card counts as the next activity. For `AntesDas8`, the activity starts before 08:00 in the time zone of the group, and it must end by 08:00 of the same day. If it does not end by then, the play fails. For `FimDeSemana`, the activity starts on Saturday or Sunday. A weekday activity never fails this play; the play only becomes `Concluida` or `Expirada`. `Mais10Min`, `Mais20Min` and `Variedade` use all activities. In a fusion, the activity must be in the window of both cards. An activity outside the window does not count and never causes a failure. Example: a play is accepted on Monday at 17:00. A gym workout on Monday at 19:00 does not count. A workout on Tuesday from 06:30 to 07:30 counts. A workout on Tuesday from 07:30 to 08:30 makes the play fail. For `DepoisDas18`, the activity starts at 18:00 or later in the time zone of the group, and it must end by 24:00 of the same day. If it ends later, the play fails (ADR 0102). An activity that starts before 18:00 does not count and never causes a failure. Example: a workout on Tuesday from 19:00 to 20:00 counts. A workout on Tuesday from 23:30 to 00:30 makes the play fail.
- The next activity: the first activity in the window that the recipient recorded (`created_at`), from the activities that start after the time of acceptance (`respondida_em`) and that are in the card window. For `Mais10Min` and `Mais20Min` (not in a fusion), all the activities on the day of the next activity that start after the acceptance add up, in the time zone of the group.
- An activity before the acceptance (ADR 0076): an activity in the window that starts before the acceptance. A live workout (`ao_vivo`) that starts before the card arrives and ends after it is also an activity before the acceptance (ADR 0096). A live workout that ends before the card arrives does not count. It counts if it meets the goal. It never causes a failure. For `Mais10Min` and `Mais20Min` (not in a fusion), it adds to the day of the next activity, and a day of activities before the acceptance can also meet the goal. It can complete a play after the next activity failed.
- An activity counts if it is the next activity or an activity before the acceptance, and it meets the goal of the card. The play is `Concluida` when an activity that counts, or the total of the `Verificada` activities of a day, meets the goal. The verification can occur after the deadline. One activity can complete more than one play.
- If the next activity does not meet the goal, the play becomes `Falhou` immediately, also before verification. For `Mais10Min` and `Mais20Min`, the play becomes `Falhou` at the end of the day if the total is too low. If the deadline comes before the end of the day, the play becomes `Expirada`. If a reviewer rejects the next activity, or an administrator cancels it, or the author deletes it, the activity after it becomes the next activity.
- A play sent before 2026-11-20 13:00 (UTC−3) keeps the old rules until it ends: each activity that starts between the play and the deadline can meet the goal, and `AntesDas8` uses the start time.
- The card window applies to all plays under the next-activity rule, including the plays already sent. Some plays that were `Falhou` can become `Aceita`, `Expirada` or `Concluida`, and the start of fatigue can change (ADR 0086).
- In the Mesa, a received play that is `Aceita` shows "Vale o próximo treino. Um treino feito depois que a carta chegou e antes do aceite também vale, se cumprir.". A received play that is `Falhou` shows "O próximo treino não cumpriu a carta.". The label of `Falhou` is "Não cumprida". The preview before the play also says "no próximo treino depois de aceitar".
- In the activity form, the message for each accepted card tells if the activity meets the goal. If the activity does not meet the goal, the message says "Postando, a carta falha e você fica com FADIGA.", and the submit opens the dialog "Postar e perder a carta?" with the button "Postar mesmo assim". An activity that starts outside the card window gets the message "Não conta pra carta de …: começa depois das 8h. A carta continua valendo." (or "não é no fim de semana" for `FimDeSemana`, or "começa antes das 18h" for `DepoisDas18`), and no dialog. For `DepoisDas18`, an activity that does not end by 24:00 gets "Não cumpre a carta de …: não termina até a meia-noite.". An activity out of the deadline gets the message "Não conta pra carta de …: está fora do prazo." and no dialog. An activity that starts before the acceptance gets "Esse treino é de antes do aceite e cumpre a carta de …." or "Não conta pra carta de …: é de antes do aceite e …." and no dialog. On "Terminar treino", a live workout that started before the card arrived gets the same messages, not "está fora do prazo" (ADR 0096).
- A played challenge card is spent immediately and never goes back to the hand (ADR 0074). This is true for all results: `Concluida`, `Recusada`, `Expirada` and `Falhou`. In a fusion, the sender loses the two cards. Before the user plays a card in the focus view, the preview tells the risk (see 3.3.2). While the preview loads, the line shows "A carta não volta." ("As cartas não voltam." for a fusion). The answer panel tells the recipient "Recusando, quem enviou recebe tudo de volta (+N EN) e ganha uma revanche. E você fica sem jogar Provocações até recarregar.".
- Exception: if a play was `Recusada` or `Expirada` before 2026-11-19 10:00 (UTC−3), its card stays in the hand of the sender.
- When a play becomes `Concluida`, the sender gets the notification `JogadaConcluida` and gets the price of the card back (see 3.3.3). When a play is `Expirada` or `Falhou`, the sender gets half of the price back (see 3.3.3). When a play is `Recusada`, the sender gets all of the price back (ADR 0089). In the three cases, the recipient gets fatigue. The sender gets `CartaRecusada` for a refusal, and `CartaNaoCumprida` for an expired or failed play (see 11).
- `GET /api/grupos/{id}/jogadas` returns the plays of the current user in the group: open plays, plays with news and plays that ended in the last 3 days. Each play has `recebida` (the user is the recipient), `nova` (the user did not see the new card or the answer yet), `objetivo` (the goal now), `cartaResposta` (the answer card that the recipient used, or `null`), `desafioDuplo` (`DesafioDuplo` created the play), `objetivosEquivalentes` (the goals that `MudancaDePlanos` can select; only for a received play that is `Enviada`, and without `Mais10Min` and `Mais20Min` if the group has no active challenge; empty for a fusion), `cartaFusao` (the second card of a fusion, or `null`), `respondidaEm` (the time of the answer, or `null`), `recompensa` (the Energy that the recipient gets if the play becomes `Concluida`, with the fusion bonus and `Aposta`) and `devolucao` (the Energy that the sender gets back, see 3.3.3; `0` otherwise), `jaCumpre` (only for a received play that is `Enviada`: an activity that started after the play already meets the goal, ADR 0076) and `tipoAtividade` (the type of `VoceVaiDe`, or `null`).
- `POST /api/grupos/{id}/jogadas/vistas` with `{ "ids": ["…"] }` marks the plays as seen (at most 50 identifiers).
- The shop page (`/jogo/loja`) shows the balance, the number of cards in the hand and the cards for sale, in three sections: "Provocações", "Respostas" and "Globais". In the mode `Jogo`, a fourth section, "Descanso", sells the rest day (see 3.3.10). Each card has the effect and the button "Comprar por N EN". The button is disabled when the balance is too low (the page shows the missing Energy) or when the hand is full. Below the balance, the page tells how to use the cards and where Energy comes from: "Você ganha EN com treinos verificados, metas da semana e cartas cumpridas.".
- A card shows a pixel frame with the name, the icon and the price. A challenge card has a coral frame. An answer card has a violet frame. A group card has a yellow frame and the label "Global". The frame and the icons are CC0 art in the app bundle (`carta-*.png`). The sparks of the fusion are also CC0 art in the bundle (`fusao.png`, 6 frames of 32 × 32 px).

### 3.3.5. Imported avatar (`Avatar`)

- A user with no imported sheet shows the default avatar (`avatar-base-masculino.png`, 8 directions, 12 animations). A user with an imported sheet shows that sheet in the scene and in the portrait.
- The page `/perfil/avatar` lets the user change the sprite sheet. A link "Trocar avatar" on the profile page opens it. The page has these buttons:
  - "Exportar folha" downloads the current sheet (the imported sheet or the default sheet).
  - "Exportar guia" downloads a guide of the same size. The guide shows the grid, the name of each row, the unused cells in grey and the anchor point. The browser makes the guide.
  - "Importar folha" opens a PNG file. The page shows the 8 directions of the new sheet in the selected animation. The user clicks "Salvar avatar" or "Cancelar".
  - "Voltar ao avatar padrão" deletes the imported file. It shows only when the user has an imported sheet.
- The sheet is a PNG with 432 by 10800 px (9 columns, 225 rows of 48 px, see `avatar-formato.md` §6). The colour type is RGBA with 8 bits, or indexed. The maximum size is 1000 KB. An animated PNG is not valid. The app does not check the drawing.
- A sheet with 432 by 6192 px (129 rows, without the 12 sport animations, ADR 0082) is also valid. With this sheet, a member with a live workout plays `treinando` in place of the sport animation.
- A sheet with 432 by 4656 px (97 rows, also without the 4 sleep animations) is also valid. With this sheet, a member that is `dormindo` shows one fixed frame of `parado`, with the letters "Z".
- The browser opens the file and checks the size. It sends an RGBA or indexed PNG without changes. It writes any other image again as an RGBA PNG. The server checks the file again and refuses an invalid one with `FOLHA_INVALIDA`. The server gives the file a random name.
- Sheets in the old side format (256 by 384 px) are not valid. Migration `022` changed all of them to the default.
- Sheets in the first 8-direction format (432 by 2352 px, 49 rows) are not valid. Migration `023` changed all imported sheets to the default.
- Each day, the server deletes the sheet files that no user has, if they are older than 1 hour.
- `GET /api/jogo/avatares` returns the sheet URL of the user and of each active member of the groups of the user.
- `GET /api/avatares/{arquivo}` returns the file only to its owner and to people who share an active group with the owner. For anyone else, it returns 404.
- The `Proprietario` or an `Administrador` of a group can use "Voltar o avatar ao padrão" on the page of a member. This deletes the imported file of that member. The action is not for the own avatar of the actor.
- An import is limited to 10 per minute for each user.

### 3.3.6. Ornaments (`Enfeite`) and showcase (`Vitrine`)

- Each achievement unlocks one `Enfeite`: an object that stands on the floor of the plaza. Its size is the real size of the object: the largest ones are as tall as an `Avatar`. Each `Enfeite` has an idle animation of 4 frames. The system calculates the `Enfeite` items from the achievements each time. No purchase is possible.
- The plant, the kettlebell and the fire evolve. The best day streak gives the fire (ADR 0104): `DiasSeguidos7` the small campfire ("Fogueirinha"), `DiasSeguidos30` the campfire with stones ("Fogueira"), `DiasSeguidos100` the brazier ("Braseiro"). The best streak gives the plant: `Sequencia4` the seedling, `Sequencia8` the plant with a flower, `Sequencia12` the small tree. The number of training days gives the kettlebell (see 10.3): `Treinos10` bronze, `Treinos50` silver, `Treinos100` gold. The kettlebell becomes larger at each level. The user has the highest level only.
- The other `Enfeite` items are: trophy on a pedestal (`DesafioCompleto`), dumbbell rack (`RatoDeAcademia`), starting blocks with running shoes (`Corredor`), sitting dog with a collar (`Andarilho`), bicycle (`Ciclista`), kiddie pool with a buoy (`Peixe`), training cones with a ball (`Craque`, "Cones de treino"), small volleyball net with a ball (`Levantador`, "Redinha de vôlei"), red punching bag on a stand (`FaixaPreta`, "Saco de pancada"), mini goal with a ball (`Boleiro`), yoga mat (`Zen`), parallel bars (`PesoDoCorpo`), rooster (`Madrugador`), street lamp (`Noturno`), flying bat with a shadow on the floor (`Notivago`, "Morcego"), party speaker (`FimDeSemana`), gym bag (`Ecletico`), kilometre marker with a small flag (`Fundista`, "Marco de quilômetro"), trail signpost (`Peregrino`, "Placa de trilha"), bicycle rack with a lock (`Estradeiro`, "Bicicletário").
- The street lamp is off during the day. It is on at dusk and at night, as the plaza lamps.
- The user has a `Vitrine` of up to 3 `Enfeite` items. It stores the code of the `Enfeite` and not the code of the achievement. An evolution keeps its place.
- A new `Enfeite` enters the `Vitrine` alone if there is room. An `Enfeite` that the user removes does not return alone.
- On the page `/perfil/avatar` and in the own focus view (`Foco`), the user selects up to 3 `Enfeite` items, changes their order, or empties the `Vitrine`. The API is `GET /api/jogo/avatar`, `PUT /api/jogo/avatar/vitrine` (error `VITRINE_INVALIDA`) and `POST /api/jogo/enfeites/vistos`.
- The scene puts the `Enfeite` items of each `Avatar` on the floor, near the `Avatar` and out of the ellipse: behind the `Avatar` at the back, to the side of the `Avatar` at the front. The number of items for each member depends on the number of members: up to 4 members, 3 items; 5 or 6 members, 2 items; 7 or more members, 1 item. The items come in the order of the `Vitrine`. The user always sees all the items of his or her own `Vitrine` on the floor, with any number of members (ADR 0105).
- No `Enfeite` stands in the centre of the ellipse (the inner 80 percent of it). Card events use this area.
- An `Enfeite` never hides the head or the body of an `Avatar` in front of it. At least half of an `Enfeite` behind an `Avatar` stays visible. An `Enfeite` never stands on the label below the feet of an `Avatar` (medal, consecutive days, `Fadiga`, `Rival`). Two `Enfeite` items never stand on the same area of floor, and one `Enfeite` never hides more than half of another `Enfeite`. The path from the door, the pull-up bar, the boxes and the planters stay clear. When there is no free floor in the usual place, the scene looks for free floor around the `Avatar`, from the usual direction to the opposite side, and then farther away. The scene does not show the item only when there is no free floor near the `Avatar`.
- When the focus view opens on a member, the other `Enfeite` items of the `Vitrine` of that member drop onto the floor. The panel of the focus view shows the full `Vitrine`. The `Vitrine` in the panel is a button. A tap opens a dialog with one line for each `Enfeite`: the image, the name, and the title and the description of the achievement of the level in the `Vitrine`, for example "Corredor · 10 treinos verificados de corrida" (ADR 0105). For another member, each line also tells "Você também tem esse.", "Você tem o seu: Kettlebell de bronze." (the user has a different level of that `Enfeite`) or "Você ainda não tem. Faltam 2 treinos no fim de semana.".
- Each `Enfeite` shows its animation at a different time from the others. With reduced motion, it shows the first frame only. The pigeon does not land on an `Enfeite`.
- Only users in the mode `Jogo` show a `Vitrine`. It is visible to the people who share an active group with the user. A user in the mode `App` shows nothing.
- When a new `Enfeite` exists, the next visit to the scene plays an animation for the user only: the `Avatar` does `comemorando` and the `Enfeite` drops onto the floor and glows, also when the number of members hides it at other times. The animation counts in the limit of 3 per visit. It does not play with reduced motion. Then the system marks the `Enfeite` as seen. Other members see the `Enfeite` in place, with no animation.
- The profile page shows the `Enfeite` image on each achievement.
- New achievement. `GET /api/jogo/avatar` returns `conquistasNovas`: the achievements that the user did not see yet, each with `conquista`, `titulo`, `enfeite` and `nomeEnfeite`. An achievement is new when its `Enfeite` is new or when the `Enfeite` went up one level. `POST /api/jogo/enfeites/vistos` records the `Enfeite` codes and the achievement codes of their levels in `enfeites_vistos`. An `Enfeite` that the user saw before this rule is not new.
- The home screen shows the dialog "Conquista liberada!" one time for the new achievements, in the two modes. In the mode `Jogo`, the dialog shows after the entry and the animations of the plaza. It shows "Você ganhou o Enfeite …", and "Já está na sua Vitrine." when applicable. Its button "Ver na Vitrine" or "Pôr na Vitrine" opens the own focus view. In the mode `App`, the dialog shows only the achievement, and its button is "Ver no Perfil". When the user closes the dialog, the app marks the achievements as seen.
- On the page `/perfil/avatar` and in the own focus view, each `Enfeite` is one line (ADR 0105). The line shows the image, the name, and the title and the description of the achievement, for example "Corredor · 10 treinos verificados de corrida". For an unlocked `Enfeite`, the achievement is that of the level that the user has. If a higher level exists, the line also shows "Próximo nível: Kettlebell de prata · 23/50". A tap on the line opens a dialog with "Como você ganhou" (unlocked) or "Como ganhar" (locked), the achievement, the list "Níveis" when the `Enfeite` has more than one level, and the text "Só treino verificado pelo grupo conta.". In the list "Níveis", each level shows its image, its name, its achievement, and "Liberado" or `atual/alvo` with what is missing. `GET /api/jogo/avatar` returns `niveis` in each item of `liberados` and `bloqueados`, from the lowest level to the highest: `conquista`, `nome`, `tituloConquista`, `descricao`, `atual`, `alvo`, `liberada` and `falta`.
- On the page `/perfil/avatar`, the user also sees the locked `Enfeite` items. A locked `Enfeite` is an `Enfeite` with no level unlocked. Each one shows a gray, faded image with a lock, what is missing (`falta`, for example "Faltam 2 treinos no fim de semana") and a progress bar with `atual/alvo`. The user cannot select a locked `Enfeite`. A tap on a locked `Enfeite` opens its dialog, with what is missing and the progress. The own focus view shows the same locked items. `GET /api/jogo/avatar` returns them in `bloqueados`. A `Vitrine` with a locked `Enfeite` gives the error `VITRINE_INVALIDA`.

### 3.3.7. Weekly rival (`Rival`)

- In each group, a user in the mode `Jogo` can choose one other member as `Rival` for each week. The rival must also be in the mode `Jogo`. The rival does not have to accept and does not lose anything.
- The week is the current week of the featured challenge. The challenge must be `Ativo`. The two users must participate in the week.
- The user can choose only before one of the two users meets the goal of the week. Pending activities count for this check. After the choice, the user cannot change or cancel it.
- The winner is the user who meets the goal first. The time is when the N-th day of the week started to count, where N is the days for each week. A day counts at the `verified_at` of the first `Verificada` activity that made the parts of the day get to 100% (see 6.1).
- `atividades.verified_at` is the time when the activity became `Verificada`. All operations that verify an activity write it.
- A result is final when it shows: `Venceu` (the user who chose won) or `Perdeu` (the rival won). The same time gives no winner. If nobody meets the goal, the result is `SemVencedor` 2 days after Sunday (the verification window). Before that, the result is `EmAndamento`.
- A win gives 15 EN to the user who chose. The rival gets nothing.
- Only the two users see their pair. The rival gets the notification `RivalEscolhido`.
- In the plaza, a mark ⚔ next to the `Avatar` shows the pair of the week: filled on the member that the user chose, outline on the member that chose the user. Only the two users see it. The panel of the focus view shows the relation in words. The focus view (`Foco`) shows the card "VS" in the hand for each member that the user can choose. There is no separate panel for the rival.
- Animations: after the choice, in the focus view, the two `Avatar` items step to the center, "VS" hits the screen and they do `provocar`. The rival sees the same steps and `provocar` on the next visit. When the result is final, the user who chose sees the winner do `comemorando`. These animations count in the limit of 3 per visit.
- The API is `GET /api/grupos/{id}/rivais`, `POST /api/grupos/{id}/rivais` (errors `SEM_DESAFIO_ATIVO`, `MODO_JOGO_NECESSARIO`, `RIVAL_INDISPONIVEL`, `RIVAL_JA_ESCOLHIDO`, `META_JA_CUMPRIDA`) and `POST /api/grupos/{id}/rivais/vistos`.
- A cancelled challenge cancels the rivals of its weeks.

### 3.3.8. Poke (`Cutucada`)

- A member can poke (`Cutucada`) another member of the same group when the other member is `dormindo` in that group (see 8.1). A member cannot poke himself or herself. A poke is free.
- A member can poke the same member in the same group one time in 24 hours.
- The poke uses one of 6 fixed messages or a text that the user writes (ADR 0064). The fixed messages are:

  | `tipo` | Text |
  |---|---|
  | `Sofa` | 🛋️ Levanta desse sofá! |
  | `Frango` | 🐔 Tá com medo do treino? |
  | `Meta` | 📉 Tua meta tá chorando. |
  | `Halter` | 🏋️ O halter sente sua falta. |
  | `Despertador` | ⏰ Acorda, dorminhoco! |
  | `Fantasma` | 👻 Sumiu, foi? |

- A written poke has the type `Livre` and a `texto` of 1 to 80 characters. An emoji counts as one character. The server changes spaces and line breaks to one space, removes control characters and removes spaces at the start and at the end. Only the recipient can read the text.

- `POST /api/grupos/{id}/cutucadas` with `{ "destinatarioId": "…", "tipo": "Sofa" }` or `{ "destinatarioId": "…", "tipo": "Livre", "texto": "…" }` sends a poke. It returns 201 with `{ "id": "…", "tipo": "Sofa", "enviadaEm": "…", "texto": null }`. Errors:
  - 400 `DADOS_INVALIDOS`: there is no recipient, the recipient is the user, the type is not in the list, a `Livre` poke has no valid text, or a fixed message has a text.
  - 404 `GRUPO_NAO_ENCONTRADO`: the user is not a member of the group.
  - 404 `MEMBRO_NAO_ENCONTRADO`: the recipient is not an active member of the group.
  - 409 `MEMBRO_ACORDADO`: the recipient is not `dormindo`.
  - 409 `CUTUCADA_RECENTE`: the user poked this member in this group in the last 24 hours.
- The recipient gets the notification `Cutucada`, with a push: "Ana te cutucou 👉 🛋️ Levanta desse sofá!", or "Ana te cutucou 👉 💬 "texto"" for a written poke. `GET /api/notificacoes` returns `cutucada` (the type) and `cutucadaTexto` (the text of a `Livre` poke, or `null`). The recipient gets it in the mode `App` and in the mode `Jogo`. A tap opens the scene of the group.
- In the focus view (`Foco`) of a member that is `dormindo`, the panel shows the button "👉 Cutucar Nome". The button opens a grid with the 6 messages and "✍️ Escrever a minha". A tap on a message sends the poke. "Escrever a minha" opens a text field with a counter (0/80), the button "Enviar" and the link "Voltar às prontas". Then the `Avatar` of the member does `acordar` and sleeps again. The panel shows "Você já cutucou Nome hoje." for 24 hours.
- `GET /api/grupos/{id}/cena` returns two more fields for each member that is `dormindo`:
  - `cutucadas`: the pokes of the last 24 hours, as `{ "total": 2, "ultimoTipo": "Sofa" }`, or `null`.
  - `cutucadoPorMimEm`: the time of the last poke of the user to this member in the last 24 hours, or `null`.
- In the plaza, a member that is `dormindo` and has pokes in the last 24 hours shows a bubble with the symbol of the last poke (💬 for a written poke, without the text). The bubble shows "×N" when there is more than one poke. All members see it.
- Wake-up bonus (Despertador): the user who poked gets 5 EN when the member trains again. The activity must:
  - be of the same group and have the state `Verificada`,
  - be recorded after the poke,
  - start a maximum of 24 hours after the poke.
- Each poke pays for the first such activity, in the order of registration. One activity pays a maximum of one time to each user who poked. Each user who poked the member gets 5 EN.

### 3.3.9. Group cards (`Global`) and group calls (`Convocacao`)

- The `TodoMundo` feature flag controls only the card `TodoMundo` (ADR 0092, ADR 0094). In production, the flag is off: the shop does not show `TodoMundo`, `POST /api/jogo/cartas` with `TodoMundo` returns 400 `CARTA_INVALIDA`, and `POST /api/grupos/{id}/convocacoes` with a `TodoMundo` card that the user has returns 400 `CARTA_INVALIDA`. The `/convocacoes` endpoints, the panel and the page are always on, for `ImitaEu`. In development and in the tests, the flag is on.

- A group card is for all of the group, not for one person (ADR 0091). There are two group cards: TODO MUNDO (`TodoMundo`, 150 EN): "Essa semana todo mundo vai de [treino]!", and IMITA EU! (`ImitaEu`, 120 EN, see 3.3.10).
- A group card uses one place in the hand. It cannot be in a fusion, and it is not an answer card. `POST /api/grupos/{id}/jogadas` with a group card returns 400 `CARTA_INVALIDA`.
- In the hand, outside the focus view, the user touches the card. The dialog "Convocar a galera" shows the activity types, the number of guests, the rewards, the refund for each guest and the button "Convocar a galera". In the focus view, the card cannot be played.
- `GET /api/grupos/{id}/convocacoes/previa?cartaId=…` returns `{ "tipos": [ … ], "convidados": 2, "recompensa": 30, "devolucaoPorPessoa": 75, "duracaoDias": 7, "bloqueio": null, "mensagem": null }`. `tipos` has all activity types except `Outro` and `Esporte`. `bloqueio` is the error code that prevents the call now.
- `POST /api/grupos/{id}/convocacoes` with `{ "cartaId": "…", "tipo": "Ciclismo" }` starts the group call and returns 201 with the call. The card is spent. The user does not pay the price again. Errors: `DADOS_INVALIDOS` (400, also for `Outro` and `Esporte`), `GRUPO_NAO_ENCONTRADO` (404), `CARTA_NAO_ENCONTRADA` (404), `CARTA_INVALIDA` (400, not a group card), `MODO_JOGO_NECESSARIO` (409), `FADIGA_ATIVA` (409), `CONVOCACAO_ATIVA` (409, the group has a call before its deadline) and `CONVOCACAO_SEM_CONVIDADOS` (409, "Ninguém mais da galera está no modo Jogo."). An error does not spend the card.
- The guests are the host and the active members in the mode `Jogo` at that time. Members who join the group or the mode `Jogo` later are not guests. Each guest, except the host, gets the notification `Convocacao` (list and phone). There are no reminders.
- The deadline is 7 days after the start. It does not follow the challenge week. The type and the deadline do not change.
- `PUT /api/grupos/{id}/convocacoes/{convocacaoId}/participacao` with `{ "decisao": "Aceita" }` answers the call, before the deadline. A guest without an answer can send `Aceita` ("Tô dentro!") or `Recusada` ("Dessa vez não · FADIGA"). After `Aceita`, the guest can send `Desistiu` ("Sair · FADIGA") if no activity counts or can still count. The host cannot leave. Errors: `CONVOCACAO_NAO_ENCONTRADA` (404, also for a user who is not a guest), `CONVOCACAO_ENCERRADA` (409), `DECISAO_INVALIDA` (409, the answer is final) and `TREINO_JA_CONTA` (409).
- A guest meets the call with an activity of the guest in the group, of the selected type, that starts from the start of the call to before the deadline and is `Verificada`. The guest must accept before the deadline. An activity before the acceptance also counts. The verification can occur after the deadline. Other activity types never cause a failure. An open call does not stop the user from recording activities.
- Status of the call: `Ativa`, `AguardandoVerificacao` (after the deadline, with an activity in verification) and `Encerrada`. Status of a guest: `Pendente`, `Participando`, `AguardandoVerificacao`, `Concluida`, `Recusada`, `Desistiu`, `Falhou`, `Expirada` (no answer before the deadline) and `ForaDoGrupo` (the guest left the group before a final result).
- Fatigue (see 3.3.3): `Recusada` gives the charges of a refusal. `Expirada` gives the charges of an expiry. `Falhou` and `Desistiu` give the charges of a failure. `Concluida` removes 1 charge. `ForaDoGrupo` gives no fatigue. A guest with fatigue can accept and meet the call.
- Energy: each guest with `Concluida` gets 30 EN, also the host. The host gets the price back in parts. The part is `floor(price / other guests)`. Each other guest with `Concluida`, `Recusada` or `ForaDoGrupo` gives all of the part. Each other guest with `Expirada`, `Falhou` or `Desistiu` gives half of the part, rounded down. When all results are final, the host also gets the remainder: the price minus the halves that did not come back. Example with 3 other guests: the part is 50 EN; a guest who fails gives 25 EN.
- `GET /api/grupos/{id}/convocacoes` returns `{ "destaque": …, "recentes": [ … ] }`. `destaque` is the call that the panel in the game screen shows: the call before its deadline, or the last call with a best pose vote that opened in the last 3 days (see IMITA EU!), or `null`. At the deadline, a call without a vote leaves the panel immediately, also when an activity is still in verification. `recentes` has the 10 most recent calls. `GET /api/grupos/{id}/convocacoes/{convocacaoId}` returns one call. A call has `situacao`, `concluidas`, `minhaSituacao`, `minhaRecompensa`, `podeSair`, `participantes` and, only for the host, `devolucao` and `devolucaoPorPessoa`.
- In the game screen, outside the focus view, a panel above the hand shows the call: the label "Global", the name, "Essa semana todo mundo vai de …!", "Lançado por …", the time that remains, "N de M concluíram", the faces with ✓ and the part of the user. The texts are "Tô dentro!", "Dessa vez não · FADIGA", "Sair", "Sair · FADIGA", "Treino registrado! Aguardando verificação." and "Missão cumprida! +30 EN". "Detalhes" opens `/grupos/{id}/convocacoes/{convocacaoId}`, with all guests and "Convocações anteriores". The section "Convocações" of the group page (`/grupos/{id}`), below "Todos os desafios", shows the calls in `recentes`, also the active call. Each row shows the pose or the activity type, the name, the host, the dates, and "N de M concluíram", and opens the page of the call. A call that is not final also shows a label: the time that remains, "Esperando verificações" or "Votação aberta". The section does not show if the group has no calls. Guests who do not meet the call show "Dessa vez não", without the reason.
- The Profile page shows the line "Cartas Globais (missões, melhor pose e devoluções)" in the section "Energia".

### 3.3.10. Pose group card (`ImitaEu`, `Pose`, `Album`)

- IMITA EU! (`ImitaEu`, 120 EN) is a group card (ADR 0094, ADR 0098). The host takes a photo of a pose. For 7 days, each guest copies the pose in a photo after an activity, one time for each day with an activity. Each day with an activity must have an approved pose. All the rules of 3.3.9 apply, with the changes below. The group call has no activity type (`tipoAtividade` is `null`).
- In the hand, the dialog "Convocar a galera" shows "Faz a pose!". The button opens the camera of the app, for photos only, with the front camera. The host can take the photo again ("Refazer a pose"). Then the host touches "Convocar a galera".
- `POST /api/grupos/{id}/convocacoes/imita-eu` (multipart: `cartaId`, `arquivo`, `miniatura`, `capturadaEm`, `origemDataCaptura`) starts the group call. The photo must be a JPEG from the camera of the app (`origemDataCaptura` is `Camera`), else the endpoint returns 400 `POSE_SEM_CAMERA`. The other errors are the errors of 3.3.9. `POST /api/grupos/{id}/convocacoes` with `ImitaEu` returns 400 `CARTA_INVALIDA`, and the multipart endpoint with `TodoMundo` also returns 400 `CARTA_INVALIDA`.
- `GET /api/grupos/{id}/convocacoes/{convocacaoId}/referencia` and `/referencia/miniatura` return the photo of the host, only to members of the group. The call has `referenciaUrl`.
- The notification `Convocacao` of IMITA EU! has `situacao` `ImitaEu`. The text is "{nome} jogou o IMITA EU!: imita a pose em todo dia de treino 📸 Tô dentro?".
- Activities of the call: for a guest who takes part, each activity in the group, of any type, that started from the start of the call to before the deadline and that the user registered before the deadline. These activities are not included: `EmAndamento`, `Rejeitada`, `Anulada`, and an activity without a pose photo that the user registered before the guest accepted.
- Day of an activity: the date of the start of the activity in the time zone of the group. The pose photo of one activity is sufficient for all the activities of that day. For the host, the day of the start of the call already has the pose: the reference photo. On that day, the host does not send a pose photo and the group does not vote.
- Each activity has a pose status: `SemPose` (no photo yet; the user can send it until 30 minutes after the end or the registration of the activity, the later one), `PoseFaltou` (the time passed without a photo; while another activity of the day can still bring the pose, `prazoEm` is the end of the day), `Pendente`, `Aprovada`, `Refazer` (the first photo is rejected; the user can send one more photo until 24 hours after the rejection, also after the deadline of the call), `Recusada` (the second photo is rejected, or 24 hours passed without a new photo) and `DiaComPose` (the activity has no photo, but the day already has a pose that is `Pendente` or `Aprovada`, or the reference photo of the host).
- Pose photo in the registration: in "Terminar treino" and in "Já treinei", the box "IMITA EU! 📸 · todo dia de treino precisa da pose" shows the pose ("Original") and "Tirar a foto da pose". If the day of the activity already has the pose of the user, the box shows only "IMITA EU! 📸 · esse dia já tem a sua pose ✅ Não precisa de outra.". The photo goes with the activity. In a live activity, the app attaches the photo before the end, so the photo is evidence on time (not "Adicionada depois"), and the activity has `tipoComprovacao` `Fotografia`. After the activity is registered, the app calls `POST /api/grupos/{id}/convocacoes/{convocacaoId}/pose` with `{ "evidenciaId": "…" }`.
- If the registration has no pose photo, the app shows "Hora da pose! 📸" after the registration. The app does not show the dialog if the activity started before the call, or if the day of the activity already has the pose of the user. If the user sends the photo again after an error, the app does not upload the photo a second time. The dialog shows the pose ("Original") and the buttons "Tirar a foto da pose" and "Agora não". The camera shows the pose in a corner; a tap makes it larger. With the front camera, the pose is mirrored, as the camera image is. Then the user touches "Enviar a pose" or "Refazer".
- The pose photo is valid when: the evidence is on an activity of the call of the user; the evidence is a photo from the camera of the app; the first photo came from 5 minutes before the end of the activity to 30 minutes after the end or the registration (the later one); a second photo came only after the first photo was rejected, until 24 hours after the rejection. An activity has a maximum of two pose photos. After the deadline of the call, only a guest who takes part can send a photo, and only for an activity registered before the deadline. The server accepts the photo until 5 minutes after the time limit. Errors: `POSE_SEM_CAMERA` (400), `POSE_FORA_DO_PRAZO` (409), `POSE_JA_ENVIADA` (409), `EVIDENCIA_NAO_ENCONTRADA` (404), `CONVOCACAO_ENCERRADA` (409) and `DECISAO_INVALIDA` (409, the user refused or left). A guest without an answer accepts the call when the guest sends a pose photo.
- Pose vote ("A pose vale?"): `PUT /api/atividades/{id}/pose/voto` with `{ "vale": true }`. The vote is on the last pose photo of the activity. Only a reviewer of the activity can vote, after a reaction `Kudos` or `Suspeito` (else 409 `AVALIE_O_TREINO_PRIMEIRO`). A reviewer who reacted with `Rejeitar` does not vote on the pose. A vote does not change (409 `POSE_JA_AVALIADA`). The pose must be in evaluation (409 `POSE_ENCERRADA`). An activity without a pose photo returns 404 `POSE_NAO_ENCONTRADA`.
- Status of a pose: `Pendente`, `Aprovada` or `Recusada`. The pose is `Recusada` when the "Não vale" votes reach the number of rejections for the activity (`CalculateRejeicoesNecessarias`). The pose is `Aprovada` when all reviewers that can vote voted, when 48 hours passed after the activity or the photo was sent (the later one), or when the activity has no reviewers.
- When a vote rejects a pose photo, the user gets the notification `PoseRecusada` (with `atividadeId`): "Sua pose do IMITA EU! foi recusada. Refaz em até 24 h 📸". On the second rejection, `situacao` is `Falhou` and the text is "Sua pose foi recusada de novo: nesse treino não dá mais 😕".
- Result of a guest in IMITA EU!: a day fails when the day ended (or the deadline of the call came first) and no activity of the day can still bring the pose: each activity is `PoseFaltou` or `Recusada`. The guest fails (`Falhou`) at the first day that fails. An activity that the user registers after the day failed does not count. A guest without activities at the deadline also fails. Before the deadline, the guest is `Participando`. At the deadline, the guest meets the call (`Concluida`) when the guest has 1 day with an activity or more, and each day has a pose `Aprovada` on a `Verificada` activity. On the day of the start of the call, the host needs only one `Verificada` activity. If an activity or a pose is still in evaluation, the guest is `AguardandoVerificacao` until the last one ends.
- In IMITA EU!, a guest can leave ("Sair · FADIGA") until the deadline: `TREINO_JA_CONTA` does not apply.
- The call has `treinos`: one item for each activity of a guest, with `atividadeId`, `usuarioId`, `situacao` (the pose status), `evidenciaId` (the last pose photo) and `prazoEm` (the time limit for `SemPose` and `Refazer`; for `PoseFaltou`, the end of the day while the day is open). The call also has `diasComPose`: the days (`AAAA-MM-DD`, in the time zone of the group) on which the user who reads already has the pose.
- The call has `poses`: one item for each pose photo, with `atividadeId`, `evidenciaId`, `usuarioId`, `situacao`, `vale`, `naoVale`, `necessarios` and `meuVoto`.
- On the activity page and in the review queue, the box "IMITA EU! 📸" shows "Original" and "Imitação" side by side, the label ("Falta a pose", "A pose não veio", "Pose em avaliação", "Pose aprovada", "Pose recusada" or "O dia já tem pose"), the counts and, for a reviewer, "A pose vale?" with "✅ Vale!" and "❌ Não vale". Before the reaction, the buttons are disabled and the box shows "Avalie o treino primeiro ☝️". The review queue goes to the next activity only after the pose vote. The author sees "Tirar a foto da pose · até …" or "Refazer a pose · até …" while the time is open.
- Album (`Album`): the album has one photo of each guest with `Concluida`. Until the call is `Encerrada`, each guest chooses the photo from the approved poses on `Verificada` activities: "⭐ Essa vai pro álbum" calls `PUT /api/grupos/{id}/convocacoes/{convocacaoId}/album` with `{ "evidenciaId": "…" }`. Errors: 400 `DADOS_INVALIDOS` (not an approved pose of the user on a verified activity) and 409 `ALBUM_FECHADO`. Without a choice, the album has the most recent approved pose. The call has `minhaFotoAlbum`. The call has `album`, with `usuarioId`, `nomeExibicao`, `atividadeId`, `evidenciaId`, `votos` (only after the vote closes) and `vencedora`.
- Best pose vote: when the call is `Encerrada` and the album has 2 photos or more, the vote opens for 48 hours. The call has `votacao`, with `abreEm`, `fechaEm`, `aberta`, `bonus` and `meuVoto`. `PUT /api/grupos/{id}/convocacoes/{convocacaoId}/melhor-pose` with `{ "evidenciaId": "…" }` saves the vote of an active member of the group. Each member has one vote and can change it while the vote is open. A member cannot vote for the own photo (400 `DADOS_INVALIDOS`). A closed vote returns 409 `VOTACAO_FECHADA`.
- When the vote closes, the guests with the most votes get 10 EN each (a tie gives 10 EN to each guest in the tie). Without votes, no guest gets the bonus. The bonus is in the Energy of the group calls.
- The panel in the game screen shows the photo of the pose (a tap shows it large) and "Imita a pose de {nome} em todo dia de treino!". The host sees "Faz a sua pose de novo em todo dia de treino!". If the call has a best pose vote, the panel stays for 3 days after the vote opens, and it shows the album as a row of photos, with 👑 on the winners and the button "Votar na melhor pose". The page `/grupos/{id}/convocacoes/{convocacaoId}` shows "Álbum do IMITA EU!", with the original first, "Votar nessa", "Seu voto", the votes and "👑 Melhor pose".

### 3.3.10. Rest day (`Descanso`)

- A rest day keeps the day streak ("dias seguidos", see 10.1) on one day without an activity (ADR 0104). It is not a card. It does not use a place in the hand.
- Only users in the mode `Jogo` get rest days:
  - The shop (`/jogo/loja`) sells a rest day for 60 EN, in the section "Descanso", below the cards. In the mode `App`, the section does not show.
  - A user gets one free rest day at the day streak milestones of 7 and 30 verified days, one time for each milestone. The server saves it when the user opens the shop or the Energy (`GET /api/jogo/loja`, `GET /api/jogo/energia`).
  - A user keeps a maximum of 1 rest day. With 1, the shop does not sell another, and the free rest day of a milestone waits until the user uses the rest day.
- `POST /api/jogo/descansos` buys a rest day. Errors: `MODO_JOGO_NECESSARIO` (mode `App`), `DESCANSO_JA_GUARDADO` (the user has 1), `SALDO_INSUFICIENTE`. `GET /api/jogo/loja` returns `descanso`: `preco`, `guardados`, `maxGuardados`, `usadoEstaSemana` and `modoJogo`.
- In the calendar of the profile and of the member page (see 10.2), the day of a rest day shows a moon. The legend then shows "Descanso".
- The system uses a rest day automatically on a day D without an activity when all of these are true:
  - The streak up to the day before D has 3 or more days with an activity.
  - The week of D (Monday to Sunday) did not use a rest day yet.
  - The user had the rest day before the end of the day after D. Thus the user can get a rest day today and save yesterday.
  - The day after D has an activity, or it is today.
- Two consecutive days without an activity stop the streak. The rest day then returns to the user.
- The day of the rest day connects the streak, but it does not add to the number.
- The system calculates the use of each rest day at each read. The table `descansos` keeps only when and how the user got each rest day.

### 3.4. Forgotten password

- The login page does not have a "forgot password" function.
- The user must speak to the operator. The operator runs the command `reset-senha <email>`.
- The command closes all the login sessions of the account. It shows a link that the user can use one time, for 1 hour.
- The user opens the link and sets a new password. Then the user logs in again.

## 4. Groups

### 4.1. Create a group

- Each user can create a group. The user becomes the owner of the group.
- Data for a group: name (1 to 80 characters) and time zone (IANA name, default `America/Sao_Paulo`).
- Nobody can change the name or the time zone after the system creates the group.
- Nobody can delete a group.
- A user can be a member of more than one group.
- Group selector. A user with 2 or more groups sees a small pill with the name of the current group at the top of the tabs "Início", "Atividades" and "Grupo". The other screens do not show it. A tap opens the sheet "Seus grupos" from the bottom of the screen: one line for each group, with the first letter, the name and the number of members. The current group has a check mark. A tap on a group opens the same tab for that group. The button "Criar grupo" opens `/grupos/novo`.

### 4.2. Capacity

A group has a maximum of 10 active members.

### 4.3. Roles and permissions

| Operation | Owner | Administrator | Member |
|---|---|---|---|
| See the group, the members and the activities | Yes | Yes | Yes |
| See, make and cancel the invitation link | Yes | Yes | No |
| Create, edit and cancel a challenge | Yes | Yes | No |
| Do an administrative review of an activity | Yes | Yes | No |
| Change a role between administrator and member | Yes | No | No |
| Remove a member | All other members | Only members with the role "member" | No |
| Give the ownership to a different member | Yes | No | No |
| Leave the group | Only after the owner gives the ownership | Yes | Yes |

- When the owner gives the ownership to a member, the old owner becomes an administrator.
- The functions to change a role, remove a member and give the ownership are on the member page.
- Members see the name and the role of other members. They do not see the e-mail.
- If a user is not an active member, the system shows "not found". It does not show that the group exists.

### 4.4. Leave or remove

- When a member leaves or is removed, the access to the group stops immediately.
- The system keeps the activities and the reactions of that member.
- If a member leaves, the system cancels the invitation link that this member made.
- If an owner or administrator removes a member, the system cancels the current invitation link.
- A person who left can come back only with a new invitation. The person comes back with the role "member". The original entry date stays the same.

## 5. Invitations

- Each group has a maximum of one active invitation link.
- Many persons can use the same link. The link is valid for 7 days.
- Only the owner and the administrators can see, make and cancel the link. The link stays visible on the "Convidar amigos" page while it is valid.
- "Gerar novo link" cancels the old link and makes a new link.
- If the group is full, nobody can enter.
- A person who opens the link sees a preview before he or she enters. The preview shows the group name, the name of the person who made the link, the names of the members, the number of members and the current or next challenge. The preview does not show e-mails.
- If the link is expired, cancelled or does not exist, the message is the same: the invitation is not valid.
- A person with an account enters the group with "Aceitar convite". A person without an account creates an account on the same page.

## 6. Challenges

### 6.1. Rules

- A challenge sets the weekly goal of the group: a minimum number of days each week (1 to 7) and a minimum duration for each day (1 minute to 24 hours). The activities of one day add up.
- A challenge can have 0 to 4 type goals (`MetaPorTipo`). A type goal gives its types a minimum that is different from the minimum duration of the challenge. The minimum can be less (a hard workout, for example 20 minutes of running) or more (an activity that must not be sufficient alone, for example 90 minutes of cycling for a person who cycles to work). A type goal has one or more activity types, a minimum duration and an optional name (maximum 20 characters, for example "Pedal").
- The minimum of a type is the minimum of its type goal. A type without a type goal uses the minimum duration of the challenge. Each activity fills a part of the day: its duration divided by the minimum of its type. A day counts when the parts of the day add up to 100% or more. Example: the challenge has 60 minutes, `Ciclismo` has 90 minutes and `Corrida` has 30 minutes. 60 minutes of cycling fill 67%: the day does not count. 60 minutes of cycling and 10 minutes of running fill 67% + 33%: the day counts.
- The types of a type goal must be valid and different. A type can be in one type goal only. The minimum of a type goal is 1 minute to 24 hours, and it cannot be equal to the minimum duration of the challenge.
- The creation page has the section "Mínimo por tipo". The user adds a type goal with "Adicionar meta por tipo", selects the types with buttons, and types the minutes. The buttons of the types that are in a different type goal are disabled. The page shows a sentence with all the minimums, for example "O dia conta com 1h de treino (Pedal: 1h 30min, Corrida: 30 min)". The minimums of the goal show hours and minutes, for example "1h", "1h 30min" or "45 min". The text "Faltam N min" always shows minutes.
- The challenge page, the group page, the home page and the activity form show the type goals next to the minimum duration.
- A challenge has a name (1 to 80 characters) and an optional description (maximum 500 characters).
- A challenge has only full weeks. It starts on a Monday and stops on a Sunday, in the time zone of the group. It has a maximum of 52 weeks. The start date cannot be in the past.
- The creation page shows the next 12 Mondays as start dates and asks for the number of weeks.
- A group has only one challenge at a time. The dates of two challenges cannot overlap. A cancelled challenge does not use its dates.
- Nobody can change the goal or the dates after the system creates the challenge. The owner and the administrators can change the name and the description while the challenge is scheduled or active.
- The owner and the administrators can cancel a scheduled or active challenge. Nobody can make a cancelled challenge active again. A cancelled challenge stays visible. Its Energy stays up to the day of the cancellation (see 3.3.3).

### 6.2. Status

The system calculates the status from the dates. No person and no scheduled task changes the status.

| Status | Condition |
|---|---|
| `Agendado` | The start date is in the future. |
| `Ativo` | Today is between the start date and the end date. |
| `Encerrado` | The end date is in the past. |
| `Cancelado` | An owner or administrator cancelled the challenge. |

### 6.3. Participants

- All active members of the group participate. There is no "join" function and no "leave" function for a challenge.
- A week counts for a member only if the week started on or after the day when the member entered the group. Example: a person enters on a Tuesday. The first week that counts starts on the next Monday.
- For the weeks before the entry, the history shows "não participou".
- A member who leaves the group is not in the challenge results.

### 6.4. Featured challenge

The group pages and the home page show one challenge. It is the active challenge. If there is no active challenge, it is the next scheduled challenge. If there is no active or scheduled challenge, it is the most recent ended challenge. A cancelled challenge is shown only when the group has no other challenge.

## 7. Activities

### 7.1. Record an activity

An active member records an activity with these data:

- Type: `Musculacao`, `Corrida`, `Caminhada`, `Ciclismo`, `Natacao`, `Futebol`, `Volei`, `Luta`, `Yoga`, `Calistenia`, `Esporte` or `Outro`. The interface shows `Esporte` as "Outro esporte" (ADR 0082).
- Start date and time. It cannot be more than 1 hour in the future. It cannot be more than 48 hours in the past: the API returns `400 ATIVIDADE_MUITO_ANTIGA`.
- Duration: 1 minute to 24 hours.
- Description: optional, maximum 500 characters.
- Evidence: 0 to 10 items. Each item is an image or a video, in any mix (ADR 0058, 0078).

The proof method comes from the evidence:

- No evidence: `RegistroManual`.
- One or more images or videos: `Fotografia`.
- The code also has `CapturaDeTela`. The interface does not use it.

The form adds the duration to the other activities of the user on the same day in the current week (`seusSegundosPorDia`, not `Rejeitada`). The form also adds the duration to the activities of the same types (`segundosPorTipo`). It shows "Conta para a meta" when the parts of the day add up to 100% (see 6.1). If not, it shows the minutes of the selected type that are necessary: "Faltam N min no dia para contar", or "Faltam N min de [type goal] para contar" when the selected type is in a type goal. If a different type needs fewer minutes, the form adds it: "(ou M min de [type goal])" or "(ou M min de outro treino)". If the day already has activities, it shows "Você já tem N min nesse dia".

In the mode `Jogo`, below the activity types, the form shows one line for each challenge card that the user accepted in this group (see 3.3.4). The line tells if the activity in the form meets the goal: "Esse treino cumpre a carta de Ana.", "Não cumpre a carta de Ana: é Ciclismo. Postando, a carta falha e você fica com FADIGA.", "…: não é no fim de semana. …", "…: não termina até as 8h. …", "Não conta pra carta de Ana: está fora do prazo." or, for `Mais10Min` and `Mais20Min`, "Conta pra carta de Ana: até o fim desse dia, os treinos precisam somar 50 min.". The time window starts when the user accepts. The line is only a hint. It uses the time zone of the device. The server decides when the activity is `Verificada`. If the activity makes a card fail, the submit asks for confirmation first (see 3.3.4).

Nobody can edit an activity. To correct a mistake, the author deletes the activity and records it again (see 7.6), or an administrator voids it (see 8.4).

The form sends the header `Idempotency-Key` with a UUID. If the user submits the same data again, the form uses the same key. Different data gets a new key. When the key already exists for the user in the same group, the API does not create a new activity. It returns the existing activity with `200` instead of `201`, also when the review queue of the user is no longer empty. The same key in a different group returns `422 CHAVE_IDEMPOTENCIA_REUTILIZADA`. A key that is not a UUID returns `400 DADOS_INVALIDOS`. Without the header, the API always creates a new activity.

A member with activities in his or her review queue (see 8.6) cannot record an activity in that group. The API returns `409 AVALIACOES_PENDENTES`. Any reaction (`Kudos`, `Suspeito` or `Rejeitar`) removes an activity from the queue.

A member with a received challenge card that waits for an answer, in any group, cannot record an activity in any group (ADR 0076). The API returns `409 CARTA_SEM_RESPOSTA` ("Responda a carta que você recebeu antes de registrar um treino."). The form shows the button "Responder a carta" (see 3.3.2). The sender of the card is not blocked. Evidence uploads and Movr drafts are not blocked. A live workout (`EmAndamento`) can start while the card waits, after the user chooses "Responder depois do treino" (ADR 0086, see 3.3.2). The regular post of an activity still returns `409`.

When the queue is not empty, the form page does not show the form. It shows only the notice "N treinos esperam sua avaliação", for all entry points. The notice shows the avatars of the authors in the queue (a maximum of 5, then "+N"). The avatars come in one after the other. The notice also shows two steps: "1 Avaliar N" and "Seu treino" with a lock. The button "Começar avaliação" opens the first activity in the queue. If the API returns `409 AVALIACOES_PENDENTES` while the form is open, the application updates the queue and shows the notice. The form data stays in the draft (see below).

The form keeps a draft on the device, in IndexedDB (ADR 0058). The draft has the form fields, the prepared images and the `Idempotency-Key`. The form saves the draft when the user changes a field or an image, and before it sends the activity. Android can stop the application while the user is in the gallery. When the user opens the form again, the form loads the draft and shows "Recuperamos o registro que você não terminou." with the button "Descartar". The form deletes the draft when the activity is sent, when the user selects "Descartar", and when the user signs out (all drafts). A draft older than 48 hours is deleted. If the application stopped during the upload, the user sends the draft again: the same `Idempotency-Key` returns the same activity, and the images that arrived return `409 EVIDENCIA_JA_ANEXADA`.

### 7.1.1. Activity from a connected app (`Integracao`)

The user can connect the Movr app (ADR 0065). Movr then prepares a draft (`Rascunho`) of each workout. Movr never sends an activity. The user always sends it in the Wrexercise form.

- Connect: Movr opens `/integracoes/movr/autorizar` with a PKCE challenge, a `state` and a return address. If the user is not logged in, the application shows the login page and then opens the same link again. The page "Conectar o Movr" lists what Movr can do and what Movr cannot do. "Permitir" gets a one-time code (5 minutes) and opens the return address with the code. The page also shows the button "Voltar ao Movr". "Agora não" goes to the home page.
- The return address must be `movr://integracoes/wrexercise` or `http://127.0.0.1:{port}/wx-callback`. Other addresses get `400 DADOS_INVALIDOS`.
- Movr changes the code for a token with the PKCE verifier (`POST /api/integracoes/token`). A wrong verifier, an expired code or a used code gets `400 CODIGO_INVALIDO`. A wrong verifier also makes the code unusable. A new connection revokes the previous connection of the same app.
- The token has no expiry. It works only on `/api/integracoes/*` and only without the session cookie. Else the API returns `401 APP_NAO_AUTORIZADO`. Movr can revoke its own token (`DELETE /api/integracoes/token`).
- Draft: Movr sends `PUT /api/integracoes/rascunhos/{externalId}` with the type, the duration, the start, the end, the summary image (image only, maximum 5 MB) and a JPEG thumbnail (maximum 100 KB). `externalId` is the workout ID in Movr. The same ID replaces the data and the image of the same draft. A start more than 48 hours in the past gets `400 ATIVIDADE_MUITO_ANTIGA`. A draft that is already an activity gets `409 RASCUNHO_JA_POSTADO`.
- A draft expires 48 hours after its start. Each `PUT` deletes the expired drafts of the user that are not activities.
- Movr reads the status with `GET /api/integracoes/rascunhos/{externalId}`: `Pendente`, `Postada` or `Expirada`, and the path to open (`/importar/{id}`, or `/atividades/{id}` when the draft is an activity).
- Movr opens `/importar/{id}`. If the user has one group, the page opens the form of that group. If the user has more groups, the page "Postar em qual grupo?" lists them. If the draft is an activity, the page opens the activity. If the draft expired, the page shows "Esse treino passou do prazo".
- The form (`?rascunho={id}`) fills the type, the duration (rounded to minutes) and the start from the draft. It shows "Treino importado do Movr." The summary image is the first evidence, with a lock and the label "Movr". The user cannot remove it. The user can add 2 more images or videos and change all the fields. The device draft of the form (see 7.1) has a separate key for each imported draft.
- The form sends `rascunhoId` with `Fotografia`. In the same transaction, the server copies the image and the thumbnail of the draft to the activity, and adds the evidence with the origin `Integracao` and the end of the workout as the capture date. The server calculates the warnings as for `Exif` (see 7.5). The draft becomes `Postada`. A draft of another user, an expired draft or a draft that is already an activity gets `404 RASCUNHO_NAO_ENCONTRADO`, and the server does not make the activity.
- If the author deletes the activity (see 7.6), the draft becomes `Pendente` again.
- The browser cannot send the origin `Integracao`.
- If the review queue is not empty, the button "Começar avaliação" keeps the draft until the form opens again.
- The Settings page shows "Apps conectados" when there is an active connection. "Desconectar" revokes the token.
- The same token can also start a live workout (7.1.2) and list the groups of the user (ADR 0081): `GET /api/integracoes/grupos` returns `grupos` with `id` and `nome`, in the order that the user joined them. The page "Conectar o Movr" tells that Movr can see the group names and start the live workout. Movr cannot finish or post the workout, and cannot see the activities, the cheers or the comments. After the user finishes the workout, Movr can still send the summary image that did not arrive (7.1.2).

### 7.1.2. Live workout (`EmAndamento`)

A member can start a workout now and finish it later (ADR 0078). The record of a workout that already occurred continues to work as in 7.1.

- At the top, the form has two options: "Começar agora" and "Já treinei". "Começar agora" is the default. With an imported workout (7.1.1) or a recovered draft, the form shows only "Já treinei". With "Começar agora", the form does not keep a draft.
- With "Começar agora", the user selects only the type and taps "Começar treino". In the mode `Jogo`, below the types, the form shows one line for each challenge card that the user accepted in this group (see 7.1). The duration is not known yet, thus the line uses the shortest duration: it tells if the workout already fails the card (the type, the day, or a start after 08:00 for `AntesDas8`, or a start before 18:00 for `DepoisDas18`), for example "Não cumpre a carta de Ana: não é no fim de semana. Terminando esse treino, a carta falha e você fica com FADIGA." Otherwise it tells what the workout must do: "Esse treino vale pra carta de Ana: termine até as 8h." or "…: até o fim do dia, os treinos precisam somar 50 min.". If the workout already fails a card, "Começar treino" asks for confirmation first ("Começar e perder a carta?"). `POST /api/grupos/{id}/atividades/em-andamento` with `{ "tipo": "…" }` creates an activity with the status `EmAndamento`, `ao_vivo = true` and `started_at` = now. The response is `201`. The same request in the same group returns the open workout with `200`.
- Workout location (ADR 0080): for the types `Corrida`, `Caminhada` and `Ciclismo`, the route rules of 7.1.3 apply in place of this rule. For the other types, with "Começar agora", the form shows the checkbox "Mostrar ao grupo o local do treino", with the text "Desmarcado, a localização não sai do seu celular." The checkbox is selected by default. If it is selected, "Começar treino" shows "Buscando o local…" and the browser asks for the device position: the GPS position for a maximum of 6 seconds, then the approximate position. The request then also has `latitude` and `longitude`. If the user refuses the permission, or the device has no position, the workout starts without a location. If the checkbox is clear, the browser does not send a position. The server keeps the location in `atividades.latitude` and `atividades.longitude` only if both values are valid (latitude −90 to 90, longitude −180 to 180, not 0,0). Otherwise the workout starts without a location; the server does not refuse it.
- `GET /api/atividades/{id}` returns `latitude` and `longitude` of the workout (`null` without a location). The activity page, the review page and the timer page show "Local do treino" with the mini map (see 7.5). The timer page shows "Onde você começou. O grupo vê este local."
- The same blocks as 7.1 apply: `409 AVALIACOES_PENDENTES` and `409 CARTA_SEM_RESPOSTA`.
- A user has a maximum of one live workout, in all groups. A start in a different group, or a record of a workout that already occurred (7.1), returns `409 TREINO_EM_ANDAMENTO`.
- An activity in `EmAndamento` does not count for anything: no progress, no ranking, no Energy, no card goal, no reviewers, no review queue. Other members cannot react to it. Nobody can correct its duration. A member with a live workout is awake (see 3.3.2).
- When the workout starts, the awake members of the group get the notification `ComecouTreinar` ("Ana começou a treinar 🏋️ Bora torcer?"). Each member gets a maximum of one for each person and group in 12 hours.
- `GET /api/atividades/em-andamento` returns the live workout of the current user, or `204`: `atividadeId`, `grupoId`, `grupoNome`, `tipo`, `startedAt`, `totalEvidencias` and the 50 most recent cheers (`torcidas`).
- Timer page `/grupos/{id}/treino`:
  - It shows "AO VIVO", the type, the time since the start (from `startedAt` of the server, thus it continues after a reload or on a different device), and the `Avatar` of the user. The `Avatar` plays `correr` for `Corrida`, `andar` for `Caminhada` and `treinando` for the other types.
  - At 15, 30, 45, 60, 90, 120 and 180 minutes, the page shows a message ("30 min! Segue firme 💪") and the `Avatar` plays `comemorar` for 4 seconds. Only a milestone that occurs with the page open shows.
  - With a challenge, it shows if the workout already counts for the goal of the day, or the minutes that are necessary.
  - The buttons "Câmera" and "Galeria" send each photo or video immediately, up to 10 items. Above the buttons, a row of thumbnails shows the items that the user sent. A tap opens the full-screen gallery. The caption of the gallery uses the time since the start. A video must have 1 minute or less. The photos and videos of the live workout never have a location: only the workout start has a location (ADR 0080).
  - "Manter a tela acesa" keeps the screen on (Screen Wake Lock), if the browser supports it. While the device records a route (7.1.3), the option is on and the user cannot clear it.
  - The page asks the server again each 15 seconds. When a new cheer arrives, the name shows above the `Avatar` and the `Avatar` celebrates.
  - If a challenge card arrives, the page shows "Uma carta chegou! Ela espera você terminar o treino." The arrival of the card (`Chegada`) waits for the end of the workout.
- When the application opens with a live workout, it opens the timer page, in the two modes, also from the address `/`. On all other pages, a "AO VIVO mm:ss" button shows above the tab bar. It opens the timer page.
- "Terminar treino" opens a short form:
  - The duration starts at the time since the start, in whole minutes. The user can only make it smaller (minimum 1 minute), for example after the user forgot to finish. Before 1 minute, the button "Enviar treino" is disabled and the form shows the seconds that remain.
  - If the time is more than 4 hours, the user must select "Treinei mesmo … seguidos" or make the duration smaller.
  - Description: optional. In the mode `Jogo`, the form shows the card lines of 7.1 and asks for confirmation if the workout makes a card fail.
  - Review queue first (ADR 0099): if the review queue of the user in this group is not empty (see 8.6), "Terminar treino" does not show the form. It shows "N treinos esperam sua avaliação", the text "Primeiro você confere os treinos da galera, depois termina o seu. O tempo do seu treino para de contar aqui.", the button "Começar avaliação" and "Continuar treinando". The page scrolls to this message. "Começar avaliação" opens the queue. After the last review, "Terminar meu treino" opens the timer page with the form. The duration then starts at the time between the start and the tap on "Terminar treino": the time in the queue does not count. "Cancelar treino" does not use the queue. This rule also applies to a workout that a connected app started.
  - `POST /api/atividades/{id}/terminar` with `{ "duracaoSegundos", "descricao", "tipoComprovacao" }`. If the review queue is not empty, the API returns `409 AVALIACOES_PENDENTES` and the workout stays `EmAndamento`. The duration must be 60 seconds to the time since the start. With evidence, the proof method cannot be `RegistroManual`. Otherwise: `400 DADOS_INVALIDOS`. An activity that is not `EmAndamento` returns `409 TREINO_NAO_EM_ANDAMENTO`. Only the author can finish.
  - The activity becomes `AguardandoFeedback` and `submitted_at` becomes now. Then all the rules of a new record apply: the `RegistroTardio` warning, the reviewers, the `NovaAtividade` notification, the automatic verification without reviewers, the 48-hour window and the 15 minutes to delete. The server calculates the date warnings of the evidence again with the final duration.
  - After the end, the `Avatar` celebrates and the page shows "Treino ao vivo, feito!". With a route, the page also makes the route image (7.1.3). With a day streak of 2 days or more, the page shows the fire, the number and "dias seguidos!" (see 10.1).
- "Cancelar treino" asks for a confirmation, then deletes the workout and its evidence. There is no penalty.
- A background task runs each 5 minutes. After 3 hours, the author gets the notification `TreinoLongo` ("Ainda treinando? Termine ou ajuste o seu treino"), one time. After 24 hours, the server deletes the workout and its evidence.
- Live workout from a connected app (ADR 0081). Only the token of 7.1.1 can use these routes. `externalId` is the workout ID in Movr.
  - `PUT /api/integracoes/treinos/{externalId}` with `{ "grupoId", "tipo", "latitude", "longitude", "gravarPercurso" }` starts the live workout in that group. The location is optional and follows the rules of the browser start. With `gravarPercurso: true` and the types `Corrida`, `Caminhada` or `Ciclismo`, the workout gets a route that Movr records and sends (7.1.3, ADR 0085), and the server does not keep the start location. The same blocks, the same limit of one live workout and the same `ComecouTreinar` notification apply. The response is `201` with `atividadeId`, `grupoId`, `grupoNome`, `situacao`, `url`, `startedAt`, `fimInformado`, `resumoAnexado` and `percursoUltimoSeq` (the last `seq` that the server has, −1 with no points, `null` without a route). `url` is `/grupos/{id}/treino` while the workout is `EmAndamento`, else `/atividades/{id}`.
  - The same `externalId` again returns the same workout with `200`. After the user finishes it, it returns `409 TREINO_NAO_EM_ANDAMENTO`. A live workout that the user started in the browser, in the same group, becomes the workout of the app. With `gravarPercurso: true`, it also gets a route if it has none; a route that the browser recorded stays, and Movr continues after `percursoUltimoSeq`. A live workout of a different `externalId`, or in a different group, returns `409 TREINO_EM_ANDAMENTO`.
  - `PUT /api/integracoes/treinos/{externalId}/fim` (multipart) with `duracaoSegundos` (the active time in Movr, without pauses, 1 to 86400), `endedAt` and, optionally, the summary image (`arquivo`, image only, maximum 5 MB) with a JPEG thumbnail (`miniatura`, maximum 100 KB). The workout stays `EmAndamento`. The server keeps the duration as a suggestion, with a maximum of the time since the start, and the end between the start and now. The image becomes evidence with the origin `Integracao` and the end as the capture date, one time only, if the workout has less than 10 items. Another request changes the suggestion and does not add the image again. A workout that is not `EmAndamento` returns `409 TREINO_NAO_EM_ANDAMENTO`. A deleted or expired workout returns `404 TREINO_NAO_ENCONTRADO`.
  - `PUT /api/integracoes/treinos/{externalId}/percurso/pontos` with the same body as the browser (`{ "pontos": [...] }`, 1 to 500 points) adds route points (ADR 0085). The same rules and limits as 7.1.3 apply, and the response is the same (`ultimoSeq`, `distanciaMetros`, `totalPontos`). The same batch again does not add points. Without a route: `404 PERCURSO_NAO_ENCONTRADO`. A workout that is not `EmAndamento`: `409 TREINO_NAO_EM_ANDAMENTO`. A route with 20 000 points: `409 PERCURSO_CHEIO`. An unknown `externalId`: `404 TREINO_NAO_ENCONTRADO`.
  - `PUT /api/integracoes/treinos/{externalId}/resumo` (multipart) with the summary image (`arquivo`) and the JPEG thumbnail (`miniatura`), after the user finished the workout (ADR 0083). The image becomes late evidence (see 7.2) with the origin `Integracao` and the end in the app as the capture date (else the start plus the duration). It is added one time only: another request returns `200` and does not add it again. The response is the same as the start, with `resumoAnexado`. A workout that is still `EmAndamento` returns `409 TREINO_EM_ANDAMENTO`: the summary goes with the end. An `Anulada` activity returns `409 ATIVIDADE_ENCERRADA`, an activity with 10 items `409 LIMITE_EVIDENCIAS`.
  - `DELETE /api/integracoes/treinos/{externalId}` deletes the workout and its evidence while it is `EmAndamento` (`204`). After the end, it returns `409 TREINO_NAO_EM_ANDAMENTO` and the activity stays.
  - `GET /api/integracoes/treinos/{externalId}` returns the workout, or `404 TREINO_NAO_ENCONTRADO` after a cancel or an expiry.
  - `GET /api/atividades/em-andamento` also returns `app`, `appDuracaoSegundos` and `appEndedAt`. After the end in the app, the timer page shows "Movr: treino concluído · 42 min ativos. Põe as fotos e termine aqui." "Terminar treino" starts at the suggested minutes, with a maximum of the time since the start, and shows "Sugestão do Movr: 42 min (sem as pausas)." The user can make it smaller.
  - 30 minutes after the end in the app, the author gets the notification `TreinoAppConcluido` ("Seu treino do Movr acabou. Põe as fotos e termine aqui 📸"), one time. It opens the timer page.

### 7.1.3. Route (`Percurso`)

In a live workout of the types `Corrida`, `Caminhada` and `Ciclismo`, the application records the GPS route (ADR 0084). The route does not count for progress, ranking, Energy or cards.

- Start. With "Começar agora" and one of these types, the checkbox is "Gravar o percurso e mostrar ao grupo", with the text "Mapa, distância e ritmo. O grupo não vê os primeiros e os últimos 200 m. Desmarcado, o GPS fica desligado." The checkbox is selected by default. Then "Começar treino" shows "Ligando o GPS…", asks for the permission, and sends `{ "tipo", "gravarPercurso": true }` without a position. The server creates the route only for these types. Movr can also ask for a route when it starts the workout (7.1.2, ADR 0085). With a route, the server does not keep the start location of 7.1.2.
- Record. Only the device that started the workout records, with the GPS at high accuracy. Another device shows "Gravar neste aparelho". In a workout of Movr (`app` is `Movr`), Movr records the route (with the watch GPS when it has one) and sends the points each 30 seconds and before the end. No browser records: the timer page shows "O Movr está gravando o percurso deste treino.", the distance from the server, and no "Gravar neste aparelho" and no "Modo bolso". The device does not keep points with an accuracy worse than 30 m, and keeps a point each 3 seconds or each 5 m. It keeps the points in the device (IndexedDB) until the server receives them. Each 30 seconds, and when the page shows again, it sends them: `POST /api/atividades/{id}/percurso/pontos` with `{ "pontos": [{ "seq", "em", "latitude", "longitude", "precisao", "altitude", "segmento" }] }`, 1 to 500 points. The response has `ultimoSeq`, `distanciaMetros` and `totalPontos`. The same batch again does not add points. The server ignores points that are not valid (accuracy worse than 30 m, 0,0, a time more than 60 seconds before the start or more than 60 seconds after now). Only the author can send (`403 ACESSO_NEGADO`), only while the workout is `EmAndamento` (`409 TREINO_NAO_EM_ANDAMENTO`), and only with a route (`404 PERCURSO_NAO_ENCONTRADO`). A route has a maximum of 20 000 points (`409 PERCURSO_CHEIO`). A maximum of 20 batches for each minute.
- A browser does not give the GPS position when the screen is off or the app is in the background. Thus, each return to the page starts a new segment. The gap between two segments shows as a dashed line.
- Drawing (server, from the raw points). The map ignores inaccurate points, points out of the period of the workout, a time that goes back, and jumps that are not possible for the type (6 m/s for `Caminhada`, 10 m/s for `Corrida`, 25 m/s for `Ciclismo`). Three correct points in sequence after a jump start a new segment. A gap of more than 30 seconds starts a new segment.
- Numbers (server, from the raw points in the period of the workout, in the order of `seq`). The route algorithm v1 is the same as in Movr (ADR 0085), and the browser uses a copy for the live estimate:
  - It ignores points with an accuracy worse than 30 m and jumps faster than the limit of the type. After 5 jumps in sequence, the route starts again at the new place, without the jump.
  - A Kalman filter smooths the positions, with the accuracy of each point.
  - Distance counts only while the person moves: the smoothed speed is at least 0.5 m/s (`Caminhada`), 1 m/s (`Corrida`) or 1.5 m/s (`Ciclismo`), and the person also left the place in the last 15 seconds. Distance adds a step only from 10 m (20 m for `Ciclismo`), or from the accuracy if it is larger, without the expected GPS noise.
  - A gap of 30 seconds to 2 minutes with a possible speed (3, 7 or 20 m/s) adds the straight line (a tunnel, or the screen off for a short time). A longer gap, or another `segmento`, does not add distance.
  - The climb uses a smoothed altitude and counts only changes of 3 m or more.
  - The splits have 1 km (5 km for `Ciclismo`), with the time at the exact mark. The maximum speed uses periods of 10 seconds or more and at least 200 m (250 m for `Ciclismo`).
  - The server keeps the distance, the maximum speed and the climb. The average pace (or speed) comes from the duration of the activity. The server calculates the numbers again at each batch. A route that the server did not calculate again keeps its old numbers.
- When the user finishes the workout, the device sends the points that remain. If it cannot, the form shows "Não deu para enviar o fim do percurso…" and keeps the workout open. Only the points in the final duration count: a smaller duration, at the end or in a correction (7.7), also cuts the route.
- Timer page: the section "Percurso" shows "Gravando", the distance, the average pace ("5:42 /km") or speed ("24,3 km/h" for `Ciclismo`), the map with the route and the GPS state ("Procurando o sinal do GPS…", no permission, no GPS, route full). "Modo bolso" shows a pure black screen with white numbers, like the ambient mode of a watch: the time of day, the distance, the timer, the pace and the GPS state. It covers the tabs, the notices and all other buttons, and it catches all touches. It asks for full screen and locks the screen in portrait, where the browser lets it (not on the iPhone). After a touch, it asks for full screen again. The numbers move a few pixels each minute, to protect OLED screens. The back button does not close it. To close it, the person holds "Segure para sair" for 2 seconds.
- Who sees the route. `GET /api/atividades/{id}/percurso` returns `aoVivo`, `voce`, `resumo` (`distanciaMetros`, `duracaoSegundos`, `velocidadeMedia`, `velocidadeMaxima`, `ganhoElevacaoMetros`, `parciais`, `recorde`), `segmentos` (simplified, a maximum of 600 points), `bbox`, `parceiro` and `torcidas`. Other members see the route without the first and the last 200 m in a straight line. During a live workout, the end is the current position: other members see the route about 200 m behind. If all the route is near the start or the end, they see no map. The author sees all the route and the text "O grupo não vê os primeiros e os últimos 200 m." With `?aparado=true`, the author gets the route as the group sees it. A user that is not a member, or an activity without a route: `404`.
- Map tiles: `GET /api/atividades/{id}/percurso/mapa/{z}/{x}/{y}` with the zoom 12 to 17. The tile must touch the route that the user sees, with a margin of one tile, and the route must need 36 tiles or less at that zoom. Otherwise `404`. The server gets and keeps the tiles as in 7.2 (ADR 0080). The map shows "Mapa © OpenStreetMap".
- The activity page, the review page and a dialog in the focus view (3.3.2) show the map and the numbers: distance, time, average pace or speed, maximum speed, climb (approximate, only with altitude) and the splits. The fastest split shows in a different color.
- Route image. After the end, the timer page draws an image (1080 by 1350 px) with the route as the group sees it, the numbers, the splits, the record, the cheers and the partner. In the mode `App`, it is a card with the identity of the app. In the mode `Jogo`, it has a pixel frame, a pixel route and the `Avatar` celebrating at the end of the route. `POST /api/atividades/{id}/percurso/imagem` (multipart, `arquivo` and `miniatura`) adds it as evidence with the origin `Percurso` and the end of the workout as the capture date. Only the author, only after the end (`409 ATIVIDADE_ENCERRADA` while `EmAndamento` and for `Anulada` or `Rejeitada`), one time only (`409 EVIDENCIA_JA_ANEXADA`), and only with fewer than 10 items (`409 LIMITE_EVIDENCIAS`). The image never verifies the activity and never changes the proof method: a workout with only the route image stays `RegistroManual`. If the image fails, the page shows "Tentar de novo".
- Personal record (`Recorde`). The server compares the route with the earlier routes of the same user and type that are not `Rejeitada` or `Anulada`: `Distancia` if the distance is larger than all, else `Ritmo` if the average speed is better than all (only routes of 1 km or more, 5 km for `Ciclismo`). The first route of a type has no record. The feed, the activity and the image show "Novo recorde de distância", "Novo recorde de ritmo" or "Novo recorde de velocidade". A record gives nothing.
- Trained together ("Treinaram juntos"). If a different member of the same group had a live workout with a route at the same time, for 15 minutes or more, and the two routes are 50 m or nearer in 60 percent of the samples (one each 30 seconds, a minimum of 20), the map shows the route of the partner and the text "Treinaram juntos: Bia". The Energy partnership (3.3.3) does not change.
- `GET /api/atividades/em-andamento` also returns `percurso` (`ultimoSeq`, `distanciaMetros`) or `null`. The activity and the feed return `percurso` (`distanciaMetros`, `velocidadeMedia`, `recorde`) or `null`. The feed card shows the distance and the pace.
- The activity and the feed return `marcoDiasSeguidos`: 7, 14 or 30, or `null` (ADR 0104). It is on the first `Verificada` activity of the day when the verified day streak of the author got to that milestone for the first time. The server calculates it at each read. The feed card and the activity page show the badge "🔥 N dias seguidos".
- A cancel or an expiry deletes the route.

### 7.2. Evidence

- The form has two buttons: "Câmera" and "Galeria".
  - "Câmera" opens the camera inside the application (`getUserMedia`). The user does not leave the application. The user can change between the back and the front camera. The "back" button of the phone closes the camera. If the browser cannot open the camera (no permission, no camera, camera in use), the camera shows a message that tells the user to use "Galeria".
  - The camera has two modes: "Foto" and "Vídeo". The "Vídeo" mode also asks for the microphone. It shows a countdown from 1:00 and stops at 60 seconds. The user cannot stop a recording before 2 seconds. During a recording, the user cannot close the camera, change the camera or change the mode.
  - The camera records with `MediaRecorder` (MP4 when the browser supports it, else WebM). The browser then converts the recording like a video from the gallery.
  - The camera has a timer. The button "Timer" (next to the shutter) cycles through off, 3, 5 and 10 seconds. When the timer is on, a tap on the shutter starts a countdown.
  - The user can also hold the shutter. A track with the stops 3, 5 and 10 seconds rises above it. The user drags up to a stop and releases to start the countdown. If the user releases below 3 seconds, nothing happens.
  - During the countdown, a large number shows in the middle of the screen, and the phone plays a short beep each second. A tap anywhere (or the "back" button of the phone) cancels the countdown. The user cannot close the camera, change the camera or change the mode during the countdown.
  - When the countdown ends, the camera takes the photo (with a short flash), or starts the video recording. The recording limits do not change. The date of the capture is the moment of the shot.
  - "Galeria" opens the file selector of the device, without the `capture` attribute. It accepts JPEG, PNG and WebP images and all video types.
  - A photo from the in-app camera has the origin `Camera` and the date of the capture. The server treats `Camera` like `Exif` (see 7.5).
  - A capture from the in-app camera has no EXIF. If the location checkbox is selected (see below), the camera asks the browser for the device position while it is open (`watchPosition`), and the capture gets the last position: for a photo, the position at the capture; for a video, the position at the end of the recording. The camera also asks for an approximate position when it opens, because the first GPS position can take some seconds. If a photo has no position yet, the camera shows "Buscando o local…" and waits for the first position for a maximum of 6 seconds. If the user refuses the permission, or the device has no position after this time, the capture has no location. The camera stops the location request when it closes.
  - The activity page and the full-screen gallery show the label "Câmera do app" on evidence with the origin `Camera` (`gravadaNoApp` in the API). The browser gives this origin. A user can change it.
  - The activity page and the full-screen gallery show the label "Print" on a screenshot (`print` in the API). The label tells the reviewer to examine the date in the image (ADR 0060). The browser finds a screenshot in two ways:
    - The file name is the name of a screenshot (origin `Print`, see below).
    - The image has the exact size of the device screen in physical pixels (`screen` × `devicePixelRatio`, portrait or landscape, 3 pixels of tolerance), and the EXIF has no camera make, no camera model and no date. This photo has no date: it gets `FotoSemData`.
  - The photo picker of Chrome on Android gives a copy of the file with a different name. The file date is the time of the selection. Thus a screenshot from Android Chrome has no date, but it can get the label "Print" from its size.
  - The browser sends the field `print=true`. The server ignores it on a video.
- The browser makes each image smaller before it sends it: a maximum of 1600 pixels on the longest side, JPEG quality 0.82.
- The browser also makes a thumbnail: 240 pixels, JPEG quality 0.6. The browser removes the image metadata, for example the location, from the file that it sends.
- The browser prepares each image when the user selects it. If the browser cannot process an image, it does not send it. The form shows "Não foi possível processar uma das fotos. Tente outra imagem." The browser never sends the original image file.
- Before it removes the metadata, the browser reads these data from the original file and sends them in separate fields (see 7.5):
  - The date and time when the photo was taken (EXIF `DateTimeOriginal`). If there is no EXIF date, the browser sends the date of the file, with the origin `Arquivo`. A photo from the in-app camera has the origin `Camera`.
  - If the file name is the name of a screenshot with a date and a time, the browser sends that date with the origin `Print`, before the EXIF date. Examples: `Screenshot_20261114-083012.png`, `Screenshot_20261114_083012_Strava.jpg`, `Screenshot_2026-11-14-08-30-12-345_com.strava.jpg`, `Captura de Tela 2026-11-14 às 08.30.12.png`. The time is the time of the device. iPhone screenshots do not have the date in the name.
  - The SHA-256 of the original file.
  - A 64-bit perceptual hash (`dhash`).
  - The latitude and the longitude (EXIF GPS of a photo, ISO 6709 of a video), if they exist, and only if the author selects the location option (ADR 0061).
- If a selected file has a location, the form shows the checkbox "Mostrar ao grupo o local do comprovante", with the text "Desmarcado, a localização não sai do seu celular." The checkbox is selected by default. It applies to all the evidence of the activity. The draft keeps it. If the author clears it, the browser does not send the latitude and the longitude.
- The API returns `latitude` and `longitude` for each evidence (`null` when the browser did not send them). It also returns `capturadaEm` and `origemDataCaptura` (`Exif`, `Arquivo`, `Camera`, `Print`, `Integracao`, `Percurso`; `null` when the browser did not send a date). Only the server gives `Integracao` and `Percurso`. Evidence with the origin `Percurso` shows the label "Percurso" and the type "Imagem do percurso".
- Evidence details (ADR 0080): on the activity page and the review page, a strip below the evidence carousel shows the details of the visible evidence:
  - "Foto tirada", "Vídeo gravado" or "Print feito".
  - The capture time, in the format of `formatarDataRelativa` ("Hoje, 07:42"). Without a capture date: "Sem data de captura".
  - The time related to the workout: "12 min antes do início", "Durante o treino" or "3h depois do fim". For a live workout, all captures after the start show "Durante o treino".
  - The origin of the date: "Dados da foto" (or "Dados do vídeo"), "Câmera do app", "Data do arquivo", "Nome do print", "Movr". "Data do arquivo" has a yellow background, because it is the weakest signal.
  - If the evidence has a location: a mini map of 88 pixels with a pin at the center, and the text "Mapa © OpenStreetMap". A tap on the map opens Google Maps at that position, outside the application.
- The caption of the full-screen gallery shows the same capture time, the time related to the workout and the origin, on one line. With a location, it also shows a mini map of 64 pixels.
- Mini map tiles: `GET /api/atividades/{id}/evidencias/{evidenciaId}/mapa/{dx}/{dy}` and `GET /api/atividades/{id}/mapa/{dx}/{dy}`, with `dx` and `dy` from −1 to 1. The server reads the coordinates from the database, and only for a member of the group. Otherwise it returns `404` (`EVIDENCIA_NAO_ENCONTRADA` or `ATIVIDADE_NAO_ENCONTRADA`). The zoom is 16. The server gets the tile from `tile.openstreetmap.org` one time and keeps it on the disk (`Mapas:Diretorio`, not in the backup). If the tile server does not answer, the API returns `503 MAPA_INDISPONIVEL` and the browser shows only the pin on the pattern of the application. The browser never gets data from the tile server.
- The server refuses an image if the same file (SHA-256 of the sent file or of the original file) is already evidence in any group of the user, also in the same activity. The API returns `409 EVIDENCIA_DUPLICADA`. The confirmation page shows "Esta foto já foi usada em outra atividade."
- If an evidence file does not arrive, the confirmation page shows "Um comprovante não pôde ser enviado." (or the number of files) and the reason, if the server gave one. When the cause is the connection, the upload limit (`429`) or a server error (`5xx`), the page also shows "Confira a conexão e tente de novo sem sair desta tela." and the button "Tentar de novo" (ADR 0073). The button sends only the files that did not arrive. When all the files arrive, the page shows "Pronto, os comprovantes foram enviados." The page does not offer a new attempt for a file that the server refused (`400`, `409`). If the user leaves the page, the files that did not arrive are lost.
- If the same file is already evidence of the same activity, the API returns `409 EVIDENCIA_JA_ANEXADA`, also when the activity has 10 items. This occurs when the form submits again after a lost response (see 7.1). The form counts the image as sent.
- The server accepts JPEG, PNG and WebP images and MP4 videos (ADR 0058). The maximum size is 5 MB for each image, 25 MB for each video and 100 KB for each thumbnail. The server examines the real content of the file. A thumbnail is always a JPEG.
- The server reads the boxes of each MP4 file. It does not decode the video. It refuses a video:
  - That it cannot read (no `ftyp` box first, no `moov` box, a box larger than the file, no video track, a truncated file): `400 VIDEO_INVALIDO`.
  - With a brand that it does not know, a video codec that is not H.264 (`avc1`, `avc3`), an audio codec that is not AAC (`mp4a`), or a longest side of more than 1920 pixels: `400 VIDEO_FORMATO_NAO_SUPORTADO`.
  - Shorter than 2 seconds: `400 VIDEO_MUITO_CURTO`.
  - Longer than 61 seconds: `400 VIDEO_MUITO_LONGO`.
- The `moov` box can be before or after the media data.
- When the server refuses a file, it deletes all the files of that request. No temporary file stays on the disk.
- The API returns `tipo` (`Foto` or `Video`) and `duracaoMs` (only for videos) for each evidence. Each item in the feed has `miniaturaDuracaoMs` when the first evidence is a video.
- The server sends a video with support for `Range` requests. The `<video>` element needs this to go to a different position.
- Only the author can attach evidence. During a live workout, the first evidence does not verify the activity.
- On time: the status is `EmAndamento` or `AguardandoFeedback`, or `Verificada` without reviewers, and the proof method is not `RegistroManual`. Without reviewers, the first evidence on time verifies the activity.
- Late evidence (ADR 0083): after that, the author can still attach images and videos, in all statuses except `Anulada` (`409 ATIVIDADE_ENCERRADA`), also to a `RegistroManual` activity. The server keeps `adicionada_depois = true`. Late evidence never verifies the activity, never changes the status and never changes the proof method. The limit of 10 items, the duplicate checks and the warnings (see 7.5) are the same.
- The API returns `adicionadaDepois` for each evidence, and `anexoPermitido` for the activity (`true` for the author, except when the activity is `Anulada`). The activity page shows the button "Adicionar foto ou vídeo" to the author when `anexoPermitido` is `true`, the activity is not `EmAndamento` and it has less than 10 items. The text below it is "Esqueceu o print? Depois da avaliação, a foto entra com o selo “Adicionada depois” e não muda o resultado." The button sends each file immediately, without the location. Late evidence shows the label "Adicionada depois" below the evidence and in the full-screen gallery.
- Nobody can replace evidence. Evidence is deleted only with its activity (see 7.6).
- Only active members of the group can see the evidence.
- The feed shows the thumbnail. The full image loads only when the user opens it. When the first evidence is a video, the thumbnail shows ▶ and the duration.
- The full-screen gallery shows the images and videos of one activity. The user can swipe or use the arrow keys to go to the next item. The user can tap two times to zoom an image. A video has the player controls and no zoom; the caption is hidden on a video. A video stops when the user goes to a different item. The "back" button of the phone closes the gallery.
- The activity page shows a video with its first frame and ▶. A tap opens the gallery. The page loads only the start of the video file (`preload="metadata"`).

### 7.2.1. Video

- The browser converts each video before it sends it (ADR 0058): MP4, H.264 video, maximum 1280 pixels on the longest side, 30 frames per second, about 1.2 Mbps; AAC audio, 1 channel, 64 kbps. One minute is about 9.5 MB. The converted file has no metadata from the original.
- The browser uses WebCodecs through the library `mediabunny`. The browser loads the library only when the user adds a video.
- A video must have 2 to 60 seconds. If the video is shorter, the form shows "O vídeo precisa ter pelo menos 2 segundos."
- If a video from the gallery is longer than 60 seconds, the form opens "Escolha 1 minuto do vídeo". The user moves a slider to select the start. The selection is always 60 seconds. The preview plays only the selection. "Usar este trecho" converts only the selection. The "X" button cancels and adds nothing.
- During the conversion, the form shows "Preparando o vídeo… N%" with a progress bar and the button "Cancelar".
- If the browser cannot convert (no H.264 or AAC encoder), it sends the original file without conversion (see the next item), but only if the original is MP4 or MOV, H.264, AAC or no audio, maximum 1920 pixels, maximum 25 MB and maximum 60 seconds. Else the form shows "Seu navegador não consegue preparar este vídeo. Envie fotos, ou um vídeo MP4 de até 1 minuto e 25 MB." If the video is longer than 60 seconds and the browser cannot convert, the form shows "Seu navegador não consegue recortar vídeos. Envie um vídeo de até 1 minuto."
- The thumbnail of a video is the frame at 50% (240 pixels, JPEG). The `dhash` is from the same frame. The browser also sends `dhashInicio` and `dhashFim`, from the frames at 10% and 90%.
- Before the browser sends an original file without conversion, it copies the video and audio tracks into a standard MP4 file (ADR 0073). It does not encode the tracks again. The new file has the `moov` box at the start, the duration in `mvhd`, and no metadata from the original. Safari on iPhone records fragmented MP4 with a zero duration in `mvhd`, and the server refuses that file as too short. If the copy fails, the browser sends the original file.
- The browser reads these data from the original file before the conversion: the creation date (`mvhd`, origin `Exif`; else the date of the file, origin `Arquivo`) and the location (ISO 6709). A video from the in-app camera has the origin `Camera` and the time when the recording started.
- `sha256Original` is the SHA-256 of the original file. If the original is larger than 64 MB, it is the SHA-256 of the first 8 MB, the last 8 MB and the size.
- The form preview of a video shows the thumbnail, ▶ and the duration.
- The form sends each evidence with a progress percentage: "Enviando N de M… P%".

### 7.3. Week of an activity

All weeks in the application start on Monday and stop on Sunday, in the time zone of the group.

The week of an activity is the week of its start date and time, in the time zone of the group. The system does not divide an activity between two weeks.

### 7.4. Lists of activities

- Group feed ("Atividades"): all the activities of the group, the most recent first. Filters: "Todas", "Minhas", "Pendentes", "Verificadas".
- The member page shows the activities of one member.
- The feed loads 20 activities at a time. "Carregar mais" loads the next 20.
- Each item in the feed shows the author, the type, the duration, the date, the thumbnail, the status and the reactions. If the activity has comments, the item also shows 💬 and the number of comments. If the activity has warnings (see 7.5), the item shows one short label for each type, except `FotoSemData`.

### 7.5. Warnings (`Aviso`)

The system adds warnings to an activity. All members of the group see them, also the author. The feed shows short labels. The activity page and the review page show a sentence for each warning and the text "Avisos automáticos, que podem errar."

| `Aviso` | When | Label |
|---|---|---|
| `FotoForaDoPeriodo` | The EXIF, `Camera` or `Print` date is before the start − 2 hours, after the end + 12 hours, or in the future. Or the file date is before the start − 2 hours. | "Foto de outro horário" |
| `FotoSemData` | The photo has no EXIF, `Camera` or `Print` date. A file date in or after the window does not change this. | "Foto sem data" |
| `FotoParecida` | The `dhash` has a maximum difference of 6 bits from a photo of a different activity, in any group of the user. The system compares only a `dhash` with 12 to 52 bits set, on the two sides. Images with large areas of one color, for example screenshots of apps, do not get this warning. | "Foto parecida" |
| `RegistroTardio` | The user records the activity more than 12 hours after its end. | "Registrada depois" |
| `VideoParado` | The video has the fields `dhashInicio`, `dhash` and `dhashFim` (frames at 10%, 50% and 90%). Each pair of neighbor frames has a maximum difference of 2 bits. | "Vídeo parado" |

- `FotoParecida` shows the link "Ver a outra" only when the user can see the other activity.
- `FotoSemData` and `VideoParado` only give information. The other warnings stop the automatic verification (see 8.3).
- The feed does not show the label of `FotoSemData`. The activity page and the review page show its sentence (ADR 0060).
- The `Foto*` warnings also apply to videos. The video date comes from the `creation_time` of the original MP4 file.
- When the user selects a photo or a video, the form shows the warning that it will cause: "Comprovante N: Foto de [date], fora do horário do treino. O grupo verá um aviso." or "Comprovante N: Sem data na foto. O grupo verá que não deu para conferir." For a video, the text says "Vídeo de [date]" and "Sem data no vídeo". The form calculates the warning again when the user changes the start or the duration.
- The browser gives these data. A user can change them. The warnings help the reviewers. They are not proof.

### 7.6. Delete an activity

- The author can delete his or her activity for 15 minutes after recording it (`submitted_at`), in each status but `Verificada` (ADR 0073). Reactions of all types do not stop this. The author can also delete an activity that is `EmRevisao`, `Rejeitada` or `Anulada` in these 15 minutes. If all the reviewers give `Kudos`, the status changes to `Verificada`, and then the author cannot delete.
- The author can cancel a live workout (`EmAndamento`) at all times (see 7.1.2).
- `DELETE /api/atividades/{id}`. Out of these limits, the API returns `409 EXCLUSAO_NAO_PERMITIDA`. A different member gets `403 ACESSO_NEGADO`.
- The deletion is permanent. The system deletes the reviewers, reactions, comments, notifications, warnings, evidence and image files of the activity, also the images and videos of the comments.
- A `FotoParecida` warning of a different activity that links to the deleted activity stays, without the link.
- After the deletion, the author can use the same photo again.
- The activity response has `exclusaoPermitidaAte`: the time limit for the author, or `null`. The activity page shows "Registrou errado? Dá para apagar até HH:MM" and the button "Apagar" to the author. The button asks for a confirmation. After the deletion, the page shows "Atividade apagada." and opens the group feed.
- A push notification that the system already sent stays on the device.

### 7.7. Correct the duration of an activity

- The owner and the administrators can change the duration of an activity of a different member (ADR 0068). There is no time limit.
- `PUT /api/atividades/{id}/duracao` with `duracaoSegundos` (60 to 86400) and `justificativa` (1 to 500 characters). The API returns the updated activity.
- A member that is not the owner or an administrator gets `403 ACESSO_NEGADO`.
- Nobody can correct his or her own activity. The API returns `403 CORRECAO_PROPRIA_NAO_PERMITIDA`. A different administrator must do it.
- The status can be `AguardandoFeedback`, `EmRevisao`, `Contestada` or `Verificada`. For `Rejeitada` and `Anulada`, the API returns `409 CORRECAO_NAO_PERMITIDA`.
- A missing justification, a duration out of the limits or a duration equal to the current duration gives `400 DADOS_INVALIDOS`.
- Only the duration changes. The status, the reactions, the comments, the reviewers and the review window stay the same.
- The system does not calculate the warnings again (see 7.5). The system does not send a notification to the author.
- The system keeps a record of each correction in `correcoes_duracao`: the person, the old duration, the new duration, the justification and the date. Nobody can change or delete a record.
- The activity response has `correcaoPermitida` and `correcoes`. All members of the group see the corrections on the activity page: "[name] corrigiu a duração de 3h para 1h 41min · [date]" and the justification.
- When `correcaoPermitida` is true, the activity page shows "Duração errada?" and the button "Corrigir duração". The form has the fields "Duração em minutos" (1 to 1440) and "Justificativa", and the buttons "Salvar duração" and "Cancelar". After the correction, the page shows "Duração corrigida."
- The goals, the progress, the ranking, the Energy, the plays, the rival and the profile use the new duration immediately. If a day no longer meets the goal, the user loses the Energy that came from it. The Energy balance can become negative. In that case, the user cannot buy cards until the balance is sufficient.

## 8. Community verification

### 8.1. Reviewers

- When a member records an activity, the system makes a list of reviewers. The list has all the active members of the group at that time, but not the author.
- The list does not have members that are `dormindo` in the group (ADR 0062). A member is `dormindo` when the member has no activity of the group that starts in the last 48 hours (activities with the state `Rejeitada` or `Anulada` do not count) and joined the group 48 hours ago or more. A member that is `dormindo` can see the activity but cannot react to it (403 `NAO_REVISOR`). The activity is not in the review queue of this member.
- The list does not change when members enter or leave the group, or when they go to sleep or wake up.
- The author cannot react to his or her own activity. The page does not show the reaction buttons to the author.
- If the list is empty (the author is the only member, or all the other members are `dormindo`):
  - An activity without evidence becomes `Verificada` immediately.
  - An activity with evidence becomes `Verificada` when the author attaches the first image.

### 8.2. Reactions

- Each reviewer can give one reaction: `Kudos`, `Suspeito` or `Rejeitar`.
- The reaction window is 48 hours from the time when the author recorded the activity.
- A reviewer can change his or her reaction while the window is open. A reviewer cannot remove a reaction.
- The activity page shows the reactions in one row, from left to right: `Rejeitar` (1/5 of the width), `Suspeito` (1/5) and "Dar moral" (3/5). The `Rejeitar` and `Suspeito` buttons show only the symbol. Screen readers read their names. After a reaction, its button is highlighted and the other buttons are faded. A faded button still changes the reaction.
- The list of reactions shows the reaction of the user as "Você deu moral", "Você marcou como suspeito" or "Você rejeitou". The page does not show the reaction of the user in a separate card.
- The `Rejeitar` reaction asks for a confirmation.
- The number of rejections necessary to reject an activity is:

  ```text
  rejections = min(reviewers, max(2, ceil(reviewers / 2)))
  ```

  Examples: 1 reviewer → 1. 2 reviewers → 2. 5 reviewers → 3. 9 reviewers → 5.

- The interface shows this number while the activity is `EmRevisao`.

### 8.3. Verification status

After each reaction, the system calculates the status again:

| Condition | Status |
|---|---|
| The number of `Rejeitar` reactions is equal to or more than the necessary number. | `Rejeitada` |
| There is a minimum of one `Suspeito` or `Rejeitar` reaction, but less than the necessary number. | `EmRevisao` |
| There is no negative reaction, and all reviewers reacted. | `Verificada` |
| There is no negative reaction, and some reviewers did not react. | `AguardandoFeedback` |

An administrator can also change the status to `Anulada` (see 8.4).

- `Verificada`, `Rejeitada` and `Anulada` are final. After these statuses, the system does not accept reactions.
- `Anulada` counts as `Rejeitada` in all calculations: goals, progress, Energy, plays and profile charts do not count it. The feed shows it with the label "Anulada".
- When a reviewer changes the only negative reaction to `Kudos`, the activity leaves `EmRevisao`.
- A background task runs approximately each 10 minutes. When the window closes, an activity in `AguardandoFeedback` becomes `Verificada`. If the activity has a `FotoForaDoPeriodo`, `FotoParecida` or `RegistroTardio` warning (see 7.5), it becomes `EmRevisao` and an administrator must decide. When all reviewers give `Kudos`, the activity becomes `Verificada` also with a warning.
- When the window closes, an activity in `EmRevisao` stays in `EmRevisao`. Only an administrative review can change it.
- The code has the status `Contestada`. The application does not use it.

### 8.4. Administrative review

- The owner and the administrators can decide an activity in `EmRevisao` at any time, also while the window is open.
- Nobody can decide his or her own activity. The API returns `403 REVISAO_PROPRIA_NAO_PERMITIDA`, and the activity page does not show the decision form to the author. The activity stays in `EmRevisao` until a different administrator decides.
- The decision is `Verificada`, `Rejeitada` or `Anulada`. A justification is necessary (maximum 500 characters).
- `Anulada` is for an incorrect or double record, not for a suspicion. The owner and the administrators can use it also in `AguardandoFeedback`. `Verificada` and `Rejeitada` need `EmRevisao`. In other statuses, the API returns `409 REVISAO_NAO_PENDENTE`.
- In `AguardandoFeedback`, the activity page shows "Registro errado ou em dobro?" and the button "Anular atividade" to the owner and the administrators (not to the author). The button opens the form with the justification.
- The author gets the notification "Seu treino foi anulado".
- The system keeps a record of the person, the date and the justification. Nobody can change the decision.
- The group page shows a list "Disputas para decidir" to the owner and the administrators.

### 8.5. Comments

- Active members, also the author, can write comments on all activities. The status of the activity and the time do not change this.
- A comment has text, one image or one video, or text and one image or video (ADR 0083). The text has a maximum of 500 characters.
- `POST /api/atividades/{id}/comentarios` (JSON) sends text only. `POST /api/atividades/{id}/comentarios/midia` (multipart) sends `arquivo`, the JPEG thumbnail `miniatura` and, optionally, `texto`. The file limits of the evidence apply (see 7.2): an image of 5 MB, a video of 2 to 61 seconds and 25 MB, a thumbnail of 100 KB. A bad file returns `400 MIDIA_INVALIDA` or the video code of 7.2. Without a file, or with a text that is too long, the API returns `400 DADOS_INVALIDOS`.
- The image or video of a comment is not evidence. It has no warnings, no duplicate check and no effect on the verification.
- `GET /api/atividades/{id}/comentarios` returns `midia` for each comment (`url`, `miniaturaUrl`, `tipo` and `duracaoMs`, or `null`), and `texto` can be `null`. Only active members of the group can get the files (`GET …/comentarios/{comentarioId}/midia` and `…/midia/miniatura`). Otherwise the API returns `404 MIDIA_NAO_ENCONTRADA`.
- Nobody can edit or delete a comment.
- The system accepts a maximum of 20 comments each minute from one IP address.
- The activity page shows the section "Comentários" with all comments, the oldest first. Each comment shows the author, the date and the time ("Hoje, 15:30", "Ontem, 07:10" or the date). The full date and time show when the user holds the pointer on it. An image shows below the text. A video shows the player with the thumbnail and loads only when the user starts it.
- Below the text field, a button with an image icon selects one image or video. The form shows the selected file with a button to remove it. "Comentar" is enabled with text, a file, or both. During the upload, the button shows the progress.

### 8.6. Review queue

- The "para avaliar" list shows the activities that wait for a reaction from the current user, in the open window.
- The group pages show a message when the user has activities to examine.
- The review page ("Avaliar atividade") shows one activity. After the reaction, it shows a link to the next activity in the queue.
- The next step shows immediately below the reaction buttons, above the comments (ADR 0099): the box "IMITA EU! 📸", "Indo para a próxima…", "Liberado!" or "Tudo em dia". If it is not in view, the page scrolls to it. When the reaction makes "A pose vale?" available, the page scrolls to the vote buttons. Each review page opens at the top.
- An activity without evidence shows a short line "Sem comprovante anexado".
- After the user reacts on the review page, a bar fills in 3 seconds. The box shows "Ficar aqui" and "Ir agora". Then the application opens the next activity in the queue. The user can stop this with "Ficar aqui". The application also stops it when the user starts to write a comment. If the user opens an activity that he or she already examined, the application does not go to the next activity automatically.
- The queue must be empty before the user records an activity in the group (see 7.1). When the user starts from the form page, each review page shows "Avaliação X de N", a segmented bar and "Depois: seu treino". After the last reaction, the page shows "Liberado!" with an animation, a short vibration (on devices that support it) and the button "Registrar meu treino". The application does not open the form automatically. The back button goes to "Início". The queue must also be empty before the user finishes a live workout (see 7.1.2, ADR 0099). When the user starts from "Terminar treino", the last page shows "Terminar meu treino" and the back button goes to the timer page.
- The queue has only activities in the 48-hour window. Thus, the queue cannot block a user for more than 48 hours. An activity recorded before the user entered the group does not block the user, because the user is not a reviewer.

## 9. Progress and competition

### 9.1. Weekly progress

- The activities of a user on one day add up. The day is the start date of each activity, in the time zone of the group.
- A day counts as one session when the parts of the day add up to 100% or more (see 6.1). Without type goals, this is the total of the day against the minimum duration of the challenge. A day counts as one session at most, also with a very long total.
- Additional sessions in one week do not count for other weeks.
- Definitive progress: days that get to 100% with only the `Verificada` activities.
- Provisional progress: days that get to 100% only with the activities in `AguardandoFeedback`, `EmRevisao` or `Contestada` added.
- For each day of the user that counts (`seusDias`), the progress gives the type goal whose types filled the largest part of the day (`metaPorTipoId`). It is empty when the types without a type goal filled the largest part. If two parts are equal, the types without a type goal win, and then the first type goal in the order of creation.
- On the home page, the days of the week show a small icon of that type goal. Under the days, a legend shows "Contou com [type goal]".
- In the `App` mode, under the days of the week, the home page shows a small ring with the part of today that the user filled, in percent (see 6.1). The percent includes the activities that are not verified and is never more than 100%. If the day does not count yet, the text shows each way to fill the rest, from the shortest to the longest: "Faltam 10 min de Corrida, 20 min de outro treino ou 30 min de Pedal". Without type goals, the text is "Faltam N min de treino". When the day counts, the text is "Hoje já conta". The ring does not show on a day out of the current week of the challenge, or when the user does not count in this week.
- A member completes a week when the definitive progress is equal to or more than the goal.

### 9.2. Group goal for the week

The group page shows the featured challenge first (ADR 0079):

- A card with the name, the status, the progress of the challenge ("Semana 3 de 8 · até 29 de dez.") and a bar with one part for each week.
- The rules of the challenge ("Regras do desafio") as a list: the dates and the number of weeks, the goal in days for each week, the minimum duration for each day (the activities of one day add up), the type goals (different types add up in proportion), only verified activities count, how a member wins and the tie rules (the 5 criteria of 9.3 and the same position for a full tie), the number of participants and the rule for a member who joins during the challenge (the weeks before count as 0), and the time zone.
- A link "Detalhes e seu histórico" to the challenge page.
- The ranking (see 9.3).
- One line about the current week: "Esta semana: 14/24 dias verificados do grupo · fecha em 2 dias e 5h". The first number is the total of verified days of all members in the current week, up to the goal of each member. The second number is the goal multiplied by the number of members who count in this week. A new member does not decrease the group result.

The group page does not show the weekly progress of each member. The challenge page shows it, in the section "Esta semana", only when the challenge is active.

### 9.3. Ranking

The group page and the challenge page show the ranking of the whole challenge (ADR 0090, order revised by ADR 0101). The order is:

1. Total number of verified days in the challenge. Days above the weekly goal and days in weeks without the goal also count.
2. Number of completed weeks.
3. Current streak: the number of completed weeks one after the other, from the most recent week. The current week adds to the streak only when the user completes it. Until then, the streak starts at the week before. After the end of the challenge, the last week counts as all other weeks.
4. Total verified time: the sum of the durations of the `Verificada` activities that count for the challenge.
5. Number of verified activities that count for the challenge.

Members that are equal in all 5 criteria have the same position. The next position is skipped (1, 2, 2, 4). Inside a tie, the list shows the members in the order of the display name. The display name does not change the position.

The application does not use points.

- Only verified activities change the ranking. An activity counts for the week of its start date, also when the verification comes after the end of that week. The current week counts as a completed week when the user completes the goal.
- Each item shows the position, the portrait, the first name, the number of verified days (the large number), the number of completed weeks and the streak (a flame icon, from 2 weeks). A tap on an item opens the page of the member.
- Below the first name, the item shows the day streak of the member in all groups ("N dias seguidos"), from 2 days (ADR 0104). It shows only the number, without dates or activities from other groups. The day streak does not change the order. The ranking and the group summary return it as `diasSeguidos` in each item, and the summary returns `meusDiasSeguidos` for the current user, also with no challenge.
- Each item has `semanasDisputadas`: the number of weeks, up to the current week, in which the member counts (see 9.1 and the rule for a late member). When a member has fewer weeks than the member with the most weeks, the item shows "X de Y semanas" ("2 de 3 semanas"). The weeks before the first full week of the member count as not completed.
- Below the name and the numbers, on its own line with the full width of the item, a short text tells why the member is above the next member. The text uses the first criterion that is different: "3 dias à frente de Bia", "Empate em dias, 1 semana a mais que você", "Empate em dias e semanas, sequência maior que Caio", "Empate em dias, semanas e sequência, 1h 20min a mais de treino que Bia" or "Empate até no tempo, 2 atividades a mais que Bia". When the two members have the same position, the text is "Empate em tudo com Duda: mesma posição". The last item has no text. The item does not show the total time or the number of activities.
- Below the ranking, a closed section "Como funciona a classificação" shows the 5 criteria in order, an example, and these rules: days above the goal count, an activity verified late counts for its week, the current week counts when the goal is complete, the streak loses the current week only when the week ends without the goal, a late member starts at the first full week, a full tie gives the same position, and the day streak below the name does not change the order. The section shows also when the ranking is empty.
- When the challenge ended, the title is "Classificação final".
- When the challenge is scheduled, or when nobody has a verified day, a text replaces the list.

### 9.4. History

- The challenge page shows a chart with the history of the weeks of the current user.
- The group summary shows the featured challenge, the weekly progress of the user and all the members of the ranking (see 9.3). Each ranking item has the `usuarioId` of the member.
- Each `Avatar` that has a user ID shows the portrait: the head and shoulders of the front frame of the default sheet in the app bundle. While import is paused, all users have the same default sheet (see 3.3.5). If the ID is missing, the `Avatar` shows the initials.

## 10. Profile, member page and achievements

### 10.1. Profile ("Perfil")

The profile shows the data of the current user in all his or her groups:

- Total of verified activities.
- Total time.
- Best streak.
- The date when the user joined Wrexercise: "No Wrexercise desde".
- The card "Calendário de treinos": a calendar of the last 5 weeks, from Monday to Sunday (see ADR 0103). "Today" comes from the time zone of the groups of the user. If the groups have different time zones, the first time zone that starts a new day is used. Without a group, UTC is used.
  - A day with a verified activity has a full color. A day with only activities that wait for review (`AguardandoFeedback`, `EmRevisao`, `Contestada`) has a lighter color and a dashed border. Activities with the status `Rejeitada`, `Anulada` or `EmAndamento` do not show.
  - The streak ("dias seguidos") counts the consecutive days with an activity that shows in the calendar, back from today. If today has no activity yet, the streak counts back from yesterday. The streak can start before the calendar.
  - A rest day (`Descanso`, see 3.3.10) covers one day without an activity. The day connects the streak, but it does not add to the number.
  - When the streak has 2 days or more, a band connects its days in the calendar. The band closes at the end of each week row. The last day of the streak shows a fire badge. The header of the card shows the number and the text "dias seguidos". With no streak, it shows "Sem sequência agora".
  - `GET /api/usuarios/eu/perfil` returns `calendario`: `hoje`, `inicio` (the Monday of the first week), `diasSeguidos`, `dias` (only the days with an activity in the calendar, each with `data` and `verificado`) and `descansos` (the days in the calendar that a rest day covered).
- In the mode `Jogo`, the Energia of the user (see 3.3.3).
- Achievements.
- List of groups, with the button to create a group and the invitation form.

### 10.2. Member page

- Only active members of the group can open it.
- It shows only data from that group: name, role, progress in this week, completed weeks, the card "Calendário de treinos" and the activities of the member.
- The calendar has the same rules as in the profile (see 10.1), but it uses only the activities of the member in this group. "Today" comes from the time zone of the group. `GET /api/grupos/{id}/membros/{usuarioId}/perfil` returns `calendario` with the same fields. This calendar shows the rest days (`Descanso`) to all members of the group. The system calculates their use from all the groups, as in the profile. A rest day shows and connects the streak only when the day before has an activity in this group, and the day after has an activity in this group or is today. A day with an activity only in a different group stops the streak in this calendar.
- It does not show the e-mail or the achievements.

### 10.3. Achievements

The system calculates the achievements each time. It does not keep them in the database.

Each locked achievement has the text `falta`, which tells what is missing: "Falta 1 treino no fim de semana", "Faltam 3 dias com treino", "Faltam 2 semanas seguidas com a meta batida". The profile page shows this text on the locked achievements. The home screen celebrates a new achievement (see 3.3.6).

| Achievement | Condition |
|---|---|
| Streak of 4, 8 and 12 weeks | The best streak in one challenge. The system does not add streaks from different challenges. |
| `DiasSeguidos7`, `DiasSeguidos30`, `DiasSeguidos100` | The best day streak of 7, 30 and 100 days, with only days with a verified activity, in all groups (ADR 0104). Rest days (`Descanso`) connect the days but do not add. The title is "N dias seguidos". |
| 10, 50 and 100 training days | Number of days with a verified activity, in each group. Activities that started before 2026-11-09 count one each. |
| Madrugador | 10 verified activities that started before 07:00 in the time zone of the group. |
| `DesafioCompleto` | One `Encerrado` challenge in which the user met the goal in every week that counted for the user. |
| `RatoDeAcademia`, `Corredor`, `Andarilho`, `Ciclista`, `Peixe`, `Craque`, `Levantador`, `FaixaPreta`, `Boleiro`, `Zen`, `PesoDoCorpo` | 10 verified activities of one type: `Musculacao`, `Corrida`, `Caminhada`, `Ciclismo`, `Natacao`, `Futebol`, `Volei`, `Luta`, `Esporte`, `Yoga` or `Calistenia`. The type `Outro` has no achievement. The title of `FaixaPreta` is "Faixa preta". |
| `Noturno` | 10 verified activities that started at 20:00 or later in the time zone of the group. |
| `Notivago` | 10 verified activities that started at 22:00 or later in the time zone of the group (ADR 0102). The title is "Notívago". The activities that count for `Noturno` also count for `Notivago` when they start at 22:00 or later. |
| `FimDeSemana` | 10 verified activities that started on Saturday or Sunday in the time zone of the group. |
| `Ecletico` | Verified activities of 5 different types. The type `Outro` does not count. |
| `Fundista`, `Peregrino`, `Estradeiro` | The route distance (7.1.3) of verified activities of one type: 50 km of `Corrida`, 50 km of `Caminhada`, 200 km of `Ciclismo`. The progress is in whole km ("Faltam 12 km de corrida"). Activities without a route do not count. |

- Each achievement has a progress: `atual` of `alvo`. The value `atual` is never more than `alvo`. The streak achievements use the best streak.
- The profile shows the first 4 unlocked achievements. The button "Ver todas as N conquistas" shows all of them, and "Mostrar menos" hides them again. The section "Próximas" shows the first 3 locked achievements, and the button "Ver as outras N" shows the others.
- The profile shows the unlocked achievements first. Below them, the section "Próximas" shows the locked achievements, from the nearest to the farthest. Each one shows a gray, faded `Enfeite` image with a lock, the description and a progress bar.
- For the achievements with levels (`Sequencia4`, `Sequencia8`, `Sequencia12`, `DiasSeguidos7`, `DiasSeguidos30`, `DiasSeguidos100` and `Treinos10`, `Treinos50`, `Treinos100`), the profile shows only the next locked level.
- `GET /api/usuarios/eu/perfil` returns `atual`, `alvo` and `liberada` for each achievement.
- Achievements do not change the ranking.
- Only the user sees his or her achievements and progress. Other members see only the `Enfeite` items in the `Vitrine` (see 3.3.6).
- When a user leaves a group, the user keeps the achievements from that group.

## 11. Notifications

The system makes a notification for these events:

| Event | Recipients | Code name |
|---|---|---|
| A member records an activity. | The reviewers. | `NovaAtividade` |
| A reviewer gives his or her first reaction to an activity. A changed reaction does not make a new notification. | The author. | `Reacao` |
| A member writes a comment. | The author and the persons who wrote comments, but not the writer. | `Comentario` |
| The activity becomes `Rejeitada`, `Anulada` or `EmRevisao`. | The author. | `SituacaoAlterada` |
| The activity becomes `EmRevisao`. | The administrators, but not the author. | `Disputa` |
| A member plays a card to the user. | The recipient. | `CartaRecebida` |
| The recipient accepts the card. | The sender. | `CartaAceita` |
| The recipient refuses the card. The text includes the refund: "{name} recusou a sua carta · +N EN de volta". | The sender. | `CartaRecusada` |
| An activity completes a play. | The sender. | `JogadaConcluida` |
| A play is `Falhou` or `Expirada`, and the sender gets half of the price back. | The sender. | `CartaNaoCumprida` |
| A member chooses the user as weekly rival. | The rival. | `RivalEscolhido` |
| A member pokes the user (see 3.3.8). | The member that got the poke. | `Cutucada` |
| A member starts a live workout (see 7.1.2). Maximum one for each person and group in 12 hours. | The awake members, but not the author. | `ComecouTreinar` |
| A member cheers for a live workout. | The author. | `Torcida` |
| A live workout is open for 3 hours. | The author. | `TreinoLongo` |
| A live workout ended in a connected app 30 minutes ago and is still open. | The author. | `TreinoAppConcluido` |

- `CartaNaoCumprida` has the text "{name} não cumpriu a sua carta · +N EN de volta" for `Falhou`, and "A sua carta para {name} venceu · +N EN de volta" for `Expirada`. The system creates one for each play. It creates them only for outcomes from 2026-11-22 00:00 (UTC−3), only up to 7 days after the deadline, and only when the refund is more than 0. A background task runs each 5 minutes. The notification row has the column `energia` (migration 046).
- `SequenciaEmRisco` (ADR 0104): at 20:00 or later, a user with a day streak of 3 days or more and no activity today gets "Seus N dias seguidos acabam hoje 🔥". A pending activity counts as an activity today. A live workout now stops the notification. When the user has a rest day (`Descanso`) and the current week did not use one, `situacao` is `Descanso` and the text is "Sem treino hoje, o seu Descanso segura os N dias 😴". `total` is the number of days. The time and "today" use the time zone of the day streak (see 10.1). The system sends it one time each day (table `avisos_sequencia`). A background task runs each 5 minutes. The notification has no activity, play, rival, poke or group call. Its group is the group of the most recent activity. It opens the page to record an activity.
- When an activity becomes `Verificada`, the author does not get a notification.
- The system joins unread reactions and comments of one activity into one notification with a total.
- A card or rival notification opens the home screen of the group.
- The bell on the home page and on the profile page shows the number of unread notifications.
- The notifications page shows the 50 most recent notifications. When the user opens a notification, it becomes read. "Marcar todas como lidas" marks all as read.
- Interface conventions (ADR 0099):
  - Each new page opens at the top. The browser back function keeps the scroll position of the page before.
  - The back button of a page is at the top left. On the pages that open from more than one place (the notifications page, the `Loja`, the `Convocacao` page), it goes to the page before. Without a page before, it goes to the home page.
  - A confirmation dialog has the action button and the button "Voltar". "Voltar" closes the dialog and changes nothing.
  - Small links and icons have a touch area of 44 px or more.
  - The weekly history chart shows a label on each second week when it has more than 8 weeks.
  - In the `Foco`, when a card is ready to play, the `Mao` shows the full text of the play (the objective, the reward, the time limit and the refund) above a full-width button ("Arremessar", "Jogar fusão" or "Escolher Rival").
  - After a purchase in the `Loja`, the card item shows "Na sua Mão · Jogar na praça" (a link to the home screen) or, for a `Resposta`, "Na sua Mão, pra próxima carta que chegar".
  - In the `Chegada`, after the card becomes the reply panel, the screen scrolls until the full panel is visible.
  - On the group page, the rules of the challenge are closed at first. The closed line shows "Regras do desafio" and a summary ("4 dias por semana · 40 min por dia"). A tap opens the full list. The challenge page shows the full list.
  - On the timer page, the timer card is compact, so that "Terminar treino" is nearer to the top on a short phone.
  - When a page fails to load or stops with an error, the application shows "Ops, deu ruim aqui" with the buttons "Tentar de novo" and "Ir para o início".
- The bell and the list update when the window becomes active again. The application does not poll the server.
- The user does not see notifications from groups that he or she left.
- The system deletes notifications 90 days after the last change.
- There are no e-mails and no settings for each type of notification. The only reminders are the live workout reminders (7.1) and `SequenciaEmRisco`.

### 11.1. Push notifications

- The phone or the computer can show a notification from the system, also when the application is closed. This is a push notification.
- These types make a push notification: `NovaAtividade`, `Reacao`, `Comentario`, `SituacaoAlterada`, `Disputa`, `CartaRecebida`, `RivalEscolhido`, `Cutucada`, `ComecouTreinar`, `TreinoLongo`, `TreinoAppConcluido`, `Convocacao`, `PoseRecusada` and `SequenciaEmRisco`. The types `CartaAceita`, `CartaRecusada`, `CartaNaoCumprida`, `JogadaConcluida` and `Torcida` show only in the list of the application. `ComecouTreinar` opens the home screen of the group. `TreinoLongo`, `TreinoAppConcluido` and `Torcida` open the timer page.
- The title is the name of the group. The text is the same as in the list.
- A background task sends new notifications each 30 seconds. It sends a notification only if it is not read, it changed less than 1 hour before, the user is still a member of the group and the user turned on push on one or more devices.
- When a new reaction or comment adds to an unread notification, the device gets the notification again. The new notification replaces the old one on the screen and does not make a sound again.
- A tap on the push notification marks it as read and opens the same page as the list.
- On the installed application, the icon shows the number of unread notifications, if the system supports this.
- The Settings page has the section "Notificações neste aparelho" with the button "Ativar notificações" or "Desativar notificações". "Ativar notificações" asks the browser for permission.
- If the user blocked the notifications in the browser, the section tells the user to allow them in the settings of the browser.
- On iPhone and iPad, push notifications work only in the installed application (iOS 16.4 or later). In Safari, the section tells the user to install the application.
- In the installed application, a notice at the top of all pages asks the user to turn on the notifications, with the button "Ativar". The "X" button closes it for 1 year. A cookie keeps this choice.
- The setting is for each device. One account can have a maximum of 10 devices. A device belongs to the last account that turned on push on it.
- When the user logs out, the device stops push notifications for that account.
- The server sends push notifications only to the push services of Google, Apple, Mozilla and Microsoft. Errors: `PUSH_INVALIDO` (400), `PUSH_DESLIGADO` (409, the server has no VAPID keys).
- `GET /api/notificacoes/push` returns `{ "chavePublica": "…" }`, or `null` when push is off on the server. `PUT /api/notificacoes/push` with `{ "endpoint": "…", "p256dh": "…", "auth": "…" }` saves the device. `DELETE /api/notificacoes/push?endpoint=…` removes it.
- The operator sets the VAPID keys with `Vapid__PublicKey` and `Vapid__PrivateKey`. `Wrexercise gerar-vapid` makes a new pair. On the phone, the deploy script makes the keys at the first deploy and keeps them in `.env`.

## 12. Pages and navigation

| Page | Path | Content |
|---|---|---|
| First setup | `/configuracao-inicial` | Account of the first user, when the application has no user. See 3.1.1. |
| Login | `/entrar` | E-mail and password. |
| Create account | `/criar-conta` | Account data and invitation link. |
| Invitation | `/convite#token` | Preview of the group and "Aceitar convite". |
| Reset password | `/redefinir-senha#token` | New password. |
| Root | `/` | Opens the home page of the first group. If the user has no group, it shows the options to create a group or to use an invitation. |
| Home ("Início") | `/grupos/:id/inicio` | Greeting, day streak sticker on the corner of the avatar (fire and number, from 1 day, opens the profile; ADR 0104), bell, weekly progress ring, days of the week, message about activities to examine, recent activities. In the mode `Jogo`: segmented ring around the avatar, header text that changes between greeting and progress, scene. |
| Group ("Grupo") | `/grupos/:id` | Challenge card with the rules, ranking ("Classificação"), progress of each member, disputes (administrators), members, feed, "Sair do grupo". |
| Activities | `/grupos/:id/atividades` | Group feed with filters. |
| Record activity | `/grupos/:id/atividades/nova` | Activity form. |
| Activity | `/atividades/:id` | Details, evidence, reactions, administrative review, comments. |
| Import draft | `/importar/:id` | Form to post a draft of a connected app. See 7.1.1. |
| Connect Movr | `/integracoes/movr/autorizar` | Consent screen of a connected app. See 7.1.1. |
| Live workout | `/grupos/:id/treino` | Timer of the live workout and its route. See 7.1.2. |
| Review | `/grupos/:id/revisar/:atividadeId` | One activity to examine and a link to the next. |
| Member | `/grupos/:id/membros/:usuarioId` | Member page and the administration functions. |
| Invite | `/grupos/:id/convidar` | Invitation link. |
| Create challenge | `/grupos/:id/desafios/novo` | Challenge form. |
| Challenge | `/desafios/:id` | Goal, period, weekly progress, ranking, history, edit, cancel. |
| Create group | `/grupos/novo` | Group form. |
| Profile | `/perfil` | See 10.1. |
| Avatar | `/perfil/avatar` | Change the sprite sheet and the showcase. See 3.3.5 and 3.3.6. |
| What's new | `/perfil/novidades` | All versions and their changes. See 13.4. |
| Settings | `/perfil/configuracoes` | See 3.3. |
| Notifications | `/notificacoes` | See 11. |
| Shop ("Loja") | `/jogo/loja` | See 3.3.4. |

- On a phone, a tab bar at the bottom shows "Início", "Atividades", "Grupo", "Perfil" and a button to record an activity.
- On a large screen, a side bar shows the same items.

### 12.1. Appearance

- The application uses the Wrexercise visual identity (see `docs/decisoes/0027-identidade-visual-wrexercise.md`).
- The application has a light theme and a dark theme. It uses the theme of the system.
- When the user completes the weekly goal, the progress ring changes to green and shows a short burst one time. This is also true for the segmented ring around the avatar.
- After the user records an activity, the page shows "Boa! Tá registrado." and a short burst.
- After the record and after the end of a live workout, with a day streak of 2 days or more, the page shows the fire, the number and "dias seguidos!" (ADR 0104). At 7, 14 and 30 days, it also shows "Marco de N dias: a Energia chega quando o grupo verificar.".
- If the activity moves the user nearer to a locked achievement, the same page shows one line with the nearest one: "Caixa de som: 9/10 quando o grupo verificar esse treino.", or "Caixa de som: libera quando o grupo verificar esse treino!" for the last one. If the activity is already `Verificada`, the line has no condition. The mode `Jogo` uses the name of the `Enfeite`. The mode `App` uses the title of the achievement. The line counts only the achievements of one activity: the activity type, `FimDeSemana`, `Madrugador`, `Noturno` and `Notivago`. It is a hint that the browser calculates with the time zone of the device.
- When the user has reduced motion on in the system, the application does not show these animations.

## 13. PWA and offline use

### 13.1. Installation

- The user can install the application on the home screen of the phone.
- On Android, a link inside the application scope opens the installed application. When the application is already open, a new link opens in the same window (`launch_handler`, `navigate-existing`).
- On Chromium and Android, the Settings page shows "Instalar aplicativo".
- On iOS, the Settings page tells the user to use "Compartilhar" and "Adicionar à Tela de Início".
- In the browser, a notice at the top of all pages also tells the user to install the application. On Chromium and Android, the notice has an "Instalar" button. On iOS, it shows the same instruction as the Settings page.
- The notice shows only when these conditions are true: the user is logged in, the connection is available, there is no "Nova versão disponível" notice, and the application is not installed.
- The notice does not close automatically. The user can close it with the "X" button. Then it does not show again for 30 days. A cookie keeps this choice.
- Firefox and Safari on a computer do not show the notice, because they do not let the application start an installation.

### 13.2. Offline use

- The service worker keeps only the public files of the application, such as the code and the art of the `Jogo`. It does not keep data from the API, evidence or thumbnails.
- Without a connection, the application shows "Você está sem conexão" on all pages.
- Without a connection, the user can open only the pages that he or she opened before in the same version.
- Without a connection, write operations fail immediately. The application does not keep them for later.
- Without a connection and without a login session in memory, the application shows a full "no connection" page.

### 13.3. Updates

- The application looks for a new version when the page becomes visible again.
- When a new version is available, the application shows "Nova versão disponível" and an "Atualizar" button. The page reloads only when the user pushes the button.

### 13.4. Versions and what's new

- The application has a version number in the format `X.Y.Z`. The first version is `1.0.0`.
- The file `versoes.json` keeps all versions and their changes, the newest version first. The first version in the file is the current version.
- Each version has a date and 1 to 6 short items in Portuguese. Each item has a maximum of 80 characters.
- After an update, the first time the user opens the application, a "Novidades" dialog shows the items of the new versions. The dialog has a "Bora!" button.
- When the dialog shows more than one version, it shows one version at a time, the oldest version first. Each step shows the version number, the date and a counter (for example "2 de 3").
- Each step has a "Próxima" button. Each step after the first has a "Voltar" button. Only the last step has the "Bora!" button.
- The dialog shows all the versions that the user did not see. It has no maximum.
- When the user closes the dialog before the last step, the cookie keeps the version of the current step. The next time, the dialog shows only the newer versions.
- On a device that has no record of a version, the dialog shows only the current version.
- The dialog shows the items one time on each device. A cookie (`wx_versao_vista`) keeps the last version that the user saw.
- The dialog shows only to a logged-in user. It waits while a received `Provocacao` waits for an answer (the `Chegada`).
- The Settings page shows a "Novidades" link with the current version. The link opens the "Novidades" page, which shows all versions.
- A change that the user cannot see does not change the version.

## 14. Operation

These functions are for the operator. They are not in the interface.

- `migrate`: applies the SQL migrations.
- `reset-senha <email>`: makes a link to reset a password (see 3.4).
- `GET /health` and `GET /ready`: show if the application and the database operate.
- An external monitor (UptimeRobot, free plan) sends `GET https://wx.jpgmaraujo.com.br/ready` every 5 minutes. When the answer is not 200, it sends an email and a push message to the operator. It does not monitor the backups. The configuration is only in the UptimeRobot account (see `docs/decisoes/0051-monitor-externo.md`).
- Backup on Windows (Docker): the `backup` service makes a copy of the database and of the evidence files. It keeps the copies for 7 days. The `restore` command puts a copy back. The operator must stop the application before a restore.
- Backup on the phone (`deploy/nuvem.sh`): each day, and before the migrations of each `run.bat --ssh`, the phone makes one file with the database, the avatars and the logs. It sends the file to Google Drive with `rclone`. It also sends the new evidence files to a copy of the evidence folder in Google Drive. The data is encrypted (`rclone crypt`). Google Drive keeps the daily files for 31 days, and always keeps the 7 newest. When the phone deletes an evidence file, Google Drive keeps it for 31 days. The phone keeps the 3 newest daily files.
- After each backup, the phone empties `log/app.log`. The phone keeps only the logs after the last backup. The old logs are in the backup.
- `deploy/remote-termux.sh restore [AAAAMMDD-HHMMSS]` stops the application and puts back the database, the avatars and the evidence files from Google Drive. Without a date, it uses the newest backup.
- `run.bat testar-restauracao [AAAAMMDD-HHMMSS]` tests the Google Drive backup on Windows. It does not change the phone. It downloads the daily file (the newest one, or the one of the date) and the evidence files. It puts them back in a separate, empty Docker project (`wrexercise-restauracao`) with only `db` and `app`, and applies the migrations of the current code. Then the `backup` service (`deploy/backup.sh verificar`) makes sure that `/ready` answers, shows the number of users, groups, challenges, activities, reactions, evidence files and avatars, and makes sure that each evidence file, thumbnail and avatar in the database is on the disk. It also compares the SHA-256 of each evidence file with the value in the database. At the end, it deletes the decrypted data. If a step fails, it keeps the data in `%LOCALAPPDATA%\Wrexercise\restauracao` and shows how to delete it: `run.bat testar-restauracao limpar`. It uses the `rclone` and the `rclone.conf` of `run.bat configurar-backup`. `WX_REMOTO` replaces the remote `wx-cripto`, as in `deploy/nuvem.sh`.
- `run.bat` starts the application on Windows. `run.bat --tunnel` makes the application available on the internet at `wx-dev.jpgmaraujo.com.br` through the Cloudflare tunnel `wx-dev`. This is for tests only. `run.bat --tunnel-maquina` does the same through a tunnel for this computer only, at `wx-<computer name>.jpgmaraujo.com.br`. Use it when a different computer also uses `wx-dev`: two connectors on one tunnel divide the requests between the two computers.
- `run.bat --ssh` puts the application on an Android phone through SSH. It asks for the host, the port (8022 by default), the Termux user name from `whoami` and the SSH key. It saves the answers in `%LOCALAPPDATA%\jpgma\a14.env`. `stats.bat`, `metricas.bat` and `erros.bat` use the same file. The phone runs the database, the application and its own Cloudflare tunnel as native Termux processes, with no `proxy`, no Docker and no virtual machine. Open sign-up stays off. The phone starts the processes again after a restart. The operator needs an SSH key without a password and `sshd` running in Termux. Termux is the only target. The Galaxy A14 is the production environment. It serves `https://wx.jpgmaraujo.com.br` through the Cloudflare tunnel `wx`.
  - It reads the application version from `versoes.json` and writes the version and the image tag to `app/versao.txt` on the phone (for example, `1.0.0 wrexercise:fb014a1-arm64`). The daily backup keeps this file.
  - After a successful deployment from a commit with no local changes, it makes the git tag `vX.Y.Z` on that commit and sends it to `origin`. It does this only if the tag does not exist. If this step fails, the deployment stays and `run.bat` shows a warning.
- `run.bat configurar-backup` (or `--configurar-backup`) sets up all of the backup to Google Drive. It asks questions and then:
  - installs `rclone` on the phone (`pkg`) and on the computer (it downloads the official file from downloads.rclone.org and checks its SHA-256);
  - helps you make your own OAuth client in Google Cloud and asks for its Client ID and Client secret. The shared client of `rclone` stops in 2026. The client must be in production: in testing, the login stops after 7 days;
  - opens the browser for the Google login;
  - makes the encrypted remote `wx-cripto` with random passwords;
  - copies the configuration to the phone and keeps the other remotes of the phone;
  - starts the backup task and can make a test backup;
  - can schedule `run.bat ssh-backup` on the computer.

  You can do it again. It uses the configuration that already exists on the computer or on the phone. It does not make a new encryption key without your confirmation.
- `run.bat ssh-backup` makes a backup on the phone. Then it copies the daily files of the phone to `BACKUP_DIR` on Windows. It does not copy the evidence files. It does not delete old copies on Windows.
- `stats.bat` shows how the phone runs the application. It shows CPU and memory of the `app`, the database and the tunnel. It also shows the load, memory, battery and temperature of the phone, the result of `/health` and `/ready`, database size and connections, disk use and the backups. For the backups, it shows: the time of the last backup, its source (`agendado`, `implantacao` or `manual`), the sizes of the file, the database dump, the avatars and the logs, the time to write and to send the file, the result of the upload, the time of the next scheduled backup, the time of the last successful upload, the last error with the end of `log/backup.log`, the space on the phone, and the space in Google Drive (daily files, evidence copy, deleted evidence and the account quota). It shows a warning when no upload succeeded in 26 hours or when the quota is more than 80% full. The Google Drive values come from the measurement after the last upload. `stats.bat --watch` repeats the report until Ctrl+C. It reads the SSH profile of `run.bat --ssh`. If the profile is missing or the phone does not answer, it asks for the host, port, user and key, and saves the answers. It only reads data.
- `metricas.bat` shows how people use the application in the last 30 days. `metricas.bat 90` uses the last 90 days (1 to 3650). It shows: accounts and the `Jogo` mode, active members, activities per week for each mode (with the people, the activities per person and the part before 06:00 and before 08:00), the verification results, the time to `Verificada`, the activities in `EmRevisao`, the administrator decisions, the reactions and comments, each `Aviso` type with the result of its activities, the delay between `started_at` and the registration, the evidence size per day and per video minute, the source of the capture date, the prints, the evidence with a visible location per activity type, the Energia spent per week, the cards bought, the cards of each person (bought, Energia spent, never played, played in Jogadas, used as a Resposta), the Jogadas and their answers, the 30 most recent Jogadas (sender, receiver, card, answer and the conclusion notice), the Jogadas to people with no activity in the 7 days before, and the Rivais. It does not show the `409 AVALIACOES_PENDENTES` and `400 ATIVIDADE_MUITO_ANTIGA` errors, the activities that the author deleted, or the Energia earned: the database does not keep them. The queries are in `deploy/metricas.sql`. They run in a read-only transaction. It uses the same SSH profile as `stats.bat`, and `--perfil NOME` uses a different profile.
- `deploy/remote-termux.sh reset-senha <email>` makes the reset link of a password on the phone.

## 15. Security rules that have an effect on features

- Each private operation makes sure that the user is logged in and is an active member of the group.
- The application does not show e-mails to other users.
- Invitation and password reset tokens are in the fragment of the URL (after `#`). The browser does not send the fragment to the server.
- Write operations from a different origin fail. Exception: the routes `/api/integracoes/*` without the session cookie, which use the token of a connected app (see 7.1.1).
- The application does not load fonts, icons or code from external servers.
- An error message never shows internal details. An internal error (`500 ERRO_INTERNO`) has `referencia`: 6 random letters and numbers. The application shows "Erro interno do servidor. Código: 7F3K2Q". The server log has the same code, and `erros.bat` finds it (see `docs/decisoes/0056-erros-recentes.md`).
- When the server refuses an evidence file, it writes one `Warning` line in the log, category `Wrexercise.EvidenciaRecusada` (ADR 0073). The line has the error code, the activity, the internal reason, the size and the content type. For a video, the reason has the codecs, the dimensions and the duration. The line never has the file name, the file content or the location.
- `erros.bat` shows the 10 most recent `Warning`, `Error` and `Critical` lines. It reads the current log and the log files in the backups that are on the phone, because the daily backup empties the log.

## 16. Features that the application does not have

These features are not in the application. Some are out of scope in `docs/arquitetura.md` §19.

- Edit the type, the start or the description of an activity. The author cannot edit the duration (an administrator can, see 7.7). Edit an evidence or a comment. Delete a comment. Delete an activity after 15 minutes, or an activity that is `Verificada`.
- Edit the goal or the dates of a challenge.
- Change the name or the time zone of a group. Delete a group.
- Change the e-mail of an account. Delete an account.
- Reset a password without the operator.
- More than one challenge at a time in one group. Different goals for different members.
- Points based on intensity, calories, GPS, steps, heart rate, wearables, Strava.
- Public groups, user search, private messages.
- E-mail, scheduled reminders.
- Automatic validation of images.
- Write operations without a connection.
