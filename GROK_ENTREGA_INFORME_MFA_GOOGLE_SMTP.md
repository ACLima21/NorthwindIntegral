# Dossier técnico: MFA TOTP, Google OAuth y notificaciones SMTP

Documento de trabajo para redactar después el informe académico. Describe el estado observado en la copia local de Northwind Integral, los cambios aplicados sobre esa copia y las pruebas ejecutadas el 22 de diciembre de 2026. No contiene contraseñas, `Client Secret`, claves TOTP, códigos de recuperación, tokens ni cadenas de conexión.

## A. Resumen técnico del trabajo

### Estado inicial

La aplicación ya era ASP.NET Core MVC sobre `net10.0`, con Entity Framework Core, PostgreSQL y la interfaz predeterminada de ASP.NET Core Identity. En el código local ya existían, antes de esta revisión:

- Páginas de Identity para activar el autenticador, iniciar sesión con un segundo factor y usar códigos de recuperación.
- El esquema externo Google, leído desde configuración.
- `SmtpEmailSender` (MailKit) y `OrderNotificationService`, invocados al crear un pedido.
- La plantilla `Services/EmailTemplates/PedidoCreado.html`.
- User Secrets con las claves de conexión, Google, SMTP y los usuarios de laboratorio. Los valores no se imprimieron.

Esa presencia no bastaba para dar las funciones por correctas. La revisión encontró huecos reales: la carpeta de administración de la cuenta no exigía autenticación por convención; el callback de Google sin estado OAuth terminaba en una excepción no controlada; el inicio externo omitía el segundo factor; el correo no cargaba el cliente recién guardado; el modelo de `orders.order_id` no trataba la columna como identidad y podía insertar `0`; y el archivo del remitente estaba duplicado con el nombre `SmptEmailSender.cs`.

### Funcionalidades que ya existían y se reutilizaron

- `AddDefaultIdentity`, roles, `RequireConfirmedAccount` y el proveedor de tokens por defecto, que incluye `AuthenticatorTokenProvider`.
- Páginas `EnableAuthenticator`, `LoginWith2fa`, `LoginWithRecoveryCode`, `TwoFactorAuthentication` y `ExternalLogin`.
- `wwwroot/lib/qrcode/qrcode.min.js`.
- `IEmailSender` / MailKit y la plantilla HTML de pedido.
- El `POST` de `OrdersController.Create` como evento comercial.
- Data Protection, encabezados reenviados y la validación del sello de seguridad cada un minuto.

### Modificaciones realizadas

- La carpeta `Identity/Account/Manage` exige una sesión.
- Un callback de Google inválido vuelve al login y no abre sesión.
- Si la cuenta local tiene TOTP, el inicio externo ya no lo omite.
- El alta por Google sigue sin asignar roles.
- La descarga de datos personales ya no incluye la clave del autenticador.
- El script del QR elimina el atributo `title` y el URI del DOM después de dibujar el código.
- `order_id` se omite en el `INSERT` para que PostgreSQL use la identidad.
- El aviso se construye con el cliente y las líneas cargados después de guardar, codifica los valores y separa la plantilla del envío.
- La conexión SMTP se reintenta una vez. El envío del mensaje no se reintenta.
- Un fallo de correo no revierte el pedido y el listado distingue la aceptación SMTP de un aviso de fallo.

### Arquitectura final

El navegador habla con MVC y con las páginas Razor de Identity. Identity persiste en las tablas `AspNet*` del mismo PostgreSQL que Northwind, mediante `ApplicationIdentityContext`. El segundo factor es el proveedor `Authenticator` de Identity: HMAC-SHA1 sobre la clave compartida y un contador de 30 segundos. Google es un esquema externo cuyo callback es `/signin-google`. El pedido se confirma con `SaveChangesAsync` y, después, `OrderNotificationService` rellena `PedidoCreado.html` y `SmtpEmailSender` lo entrega por SMTP con STARTTLS. No hay cola persistente ni patrón Outbox.

## B. Inventario de archivos

| Ruta | Clase, vista o configuración | Responsabilidad | Cambios | Función |
| --- | --- | --- | --- | --- |
| `Program.cs` | composición del host | Identity, Google, correo, Data Protection | Exige sesión en Manage; callback Google inválido vuelve al login | MFA, OAuth |
| `Data/NorthwindContext.cs` | `NorthwindContext` | Mapeo de Northwind | `order_id` como identidad | SMTP |
| `Controllers/OrdersController.cs` | `OrdersController.Create` | Alta de pedido | Carga cliente y líneas; no revierte si el correo falla | SMTP |
| `Services/IOrderNotificationService.cs` | interfaz | Contrato del aviso | Devuelve si el servidor aceptó el mensaje | SMTP |
| `Services/OrderNotificationService.cs` | `OrderNotificationService` | Plantilla y envío | Separa HTML y SMTP; codifica los datos | SMTP |
| `Services/SmtpEmailSender.cs` | `SmtpEmailSender` | SMTP con MailKit | Reintento solo de conexión; el archivo mal escrito se retiró | SMTP |
| `Services/EmailTemplates/PedidoCreado.html` | plantilla | Cuerpo del correo | Destinatario y flete | SMTP |
| `Areas/Identity/Pages/Account/ExternalLogin.cshtml.cs` | `ExternalLoginModel` | Alta e inicio externo | No omite TOTP; no asigna roles | OAuth, MFA |
| `Areas/Identity/Pages/Account/Manage/EnableAuthenticator.cshtml` | vista | QR y confirmación | QR local; no deja el secreto en `title` | MFA |
| `Areas/Identity/Pages/Account/Manage/DownloadPersonalData.cshtml.cs` | `DownloadPersonalDataModel` | Exportación de datos | Omite la clave TOTP | MFA |
| `Views/Orders/Index.cshtml` | listado | Resultado del aviso | Alerta de aceptación o de fallo | SMTP |
| `README.md` | documentación | Puesta en marcha | URI de Google, MFA y límite del formulario de pedido | las tres |

Las páginas de login, segundo factor y recuperación ya estaban y no se reescribieron. `Security/IdentitySeed.cs` sigue creando los cuatro usuarios de laboratorio solo en Development y no se modificó.

## C. MFA

### Configuración de Identity

`AddDefaultIdentity<IdentityUser>` registra los proveedores de tokens predeterminados. El proveedor del autenticador se llama `Authenticator`. No se implementó un TOTP propio.

Ese proveedor, en ASP.NET Core Identity 10, decodifica la clave Base32 guardada por `UserManager`, calcula HMAC-SHA1 y usa el contador `unixTime / 30`. Acepta el paso actual y dos pasos a cada lado (unos 90 segundos de desfase). No usa el modificador de usuario que sí usan los códigos de correo, y esos otros códigos salen de `Rfc6238AuthenticationService` con un paso de tres minutos. Son mecanismos distintos.

`RequireConfirmedAccount` permanece activo. El sello de seguridad se revisa cada minuto, como ya estaba configurado. Las cookies de Identity siguen protegidas por Data Protection.

### Flujo de activación

1. La cuenta entra en `/Identity/Account/Manage/EnableAuthenticator`. Sin sesión, la convención redirige al login.
2. Si no hay clave, `ResetAuthenticatorKeyAsync` genera una y la guarda en el almacén de Identity.
3. La página muestra la clave formateada y un URI `otpauth://totp/Northwind:{correo}?secret={clave}&issuer=Northwind&digits=6`.
4. El script local dibuja el QR. Después quita `title` y `data-url` para no dejar el URI en el DOM.
5. `VerifyTwoFactorTokenAsync` valida el código. Si falla, `TwoFactorEnabled` no cambia.
6. Solo entonces `SetTwoFactorEnabledAsync(user, true)`.
7. Si no había códigos de recuperación, se generan diez y la página `ShowRecoveryCodes` los muestra una vez.

### Generación del QR

El marcado está en `EnableAuthenticator.cshtml` y la biblioteca en `wwwroot/lib/qrcode/qrcode.min.js`. El URI no incluye `period`; el valor por defecto de las aplicaciones autenticadoras es 30 segundos, que es el mismo paso del proveedor `Authenticator`.

No se abrió un teléfono ni se escaneó el QR con Google Authenticator o Microsoft Authenticator. La prueba comprobó que la respuesta HTML autenticada contiene el URI y el script, y que los códigos calculados con ese algoritmo son los que el servidor acepta.

### Validación durante el inicio

`LoginModel.OnPostAsync` usa `PasswordSignInAsync`. Si el resultado es `RequiresTwoFactor`, redirige a `LoginWith2fa`. Allí `TwoFactorAuthenticatorSignInAsync` vuelve a validar con el mismo proveedor. Un código incorrecto deja el mensaje `Invalid authenticator code.` y no crea la cookie de aplicación. El cierre de sesión es el `POST` de `Logout`, que llama a `SignOutAsync`.

### Códigos de recuperación

`GenerateNewTwoFactorRecoveryCodesAsync(user, 10)` produce diez códigos. La prueba los contó en la página y no los registró. Uno permitió entrar. `CountRecoveryCodesAsync` pasó de 10 a 9. El mismo código, en un inicio posterior, fue rechazado con `Invalid recovery code entered.`

### Archivos y métodos

- `EnableAuthenticatorModel.OnPostAsync`: validar y activar.
- `LoginModel.OnPostAsync`: detectar el segundo factor.
- `LoginWith2faModel.OnPostAsync`: aceptar o rechazar el TOTP.
- `LoginWithRecoveryCodeModel.OnPostAsync`: consumir un código.
- `Program.cs`: convención `AuthorizeAreaFolder`.

### Pruebas

Se levantó la aplicación con `WebApplicationFactory` contra la base local, con un usuario nuevo de correo `@example.invalid`, sin roles, confirmado y con el bloqueo desactivado. Al final se eliminó. No se usaron las cuentas de laboratorio.

| Prueba | Resultado |
| --- | --- |
| Activación solo tras un código vigente | Obtenido. `TwoFactorEnabled` seguía en falso tras `000000` y pasó a verdadero tras el código del paso actual. |
| Página de QR | Obtenido en el HTML: URI `otpauth://totp/` y `/lib/qrcode/qrcode.min.js`. El teléfono no se vinculó. |
| Código correcto, incluso con un espacio intermedio | Aceptado en `LoginWith2fa`. |
| Código distinto de la ventana ±2 | Rechazado. |
| Código del paso `actual - 3` | Rechazado. |
| Login con MFA | La contraseña redirige a `LoginWith2fa`. |
| Un código de recuperación | Inicia sesión y deja nueve. |
| Reutilizar ese código | Rechazado. |
| Manage sin sesión | Redirección a `/Identity/Account/Login`. |

### Limitaciones

- No hubo escaneo con una aplicación de teléfono. La compatibilidad se deduce del URI estándar y del algoritmo que Identity usa en `AuthenticatorTokenProvider`, no de una captura del teléfono.
- Identity no guarda un contador de códigos TOTP ya usados. Dentro de la ventana, el mismo código sigue siendo válido. Los códigos de recuperación sí se consumen.
- La página de activación sigue en inglés, como el resto de la interfaz generada de Identity, y muestra la clave a la persona autenticada para poder copiarla. Esa pantalla no debe capturarse en un informe público.
- El script que limpia el DOM no se ejecutó en un navegador; solo se comprobó que viaja en la respuesta.

## D. Google OAuth

### Configuración

`Program.cs` lee `Authentication:Google:ClientId` y `Authentication:Google:ClientSecret`. Si falta alguna, el proceso no arranca. No están en `appsettings.json`. En esta máquina ambas claves existen en User Secrets; los valores no se documentan.

`AddGoogle` deja el callback en `/signin-google`. Las URI que el proveedor debe tener registradas son:

- `https://localhost:7158/signin-google` en el perfil `https`.
- `http://localhost:5253/signin-google` en el perfil `http`.
- `https://localhost/signin-google` cuando Nginx termina TLS.

La prueba del reto se hizo por HTTP en el host de integración. La ruta observada del `redirect_uri` fue `/signin-google`. El parámetro `client_id` terminaba en `.apps.googleusercontent.com`. La redirección no llevaba `client_secret`.

### Flujo externo

1. `Login.cshtml` muestra un botón por cada esquema externo. En la prueba el texto visible era `Google`.
2. El `POST` a `/Identity/Account/ExternalLogin` devuelve un desafío.
3. El destino observado fue el host `accounts.google.com`.
4. Un `GET /signin-google` sin cookie de correlación ni parámetro `state` responde 302 hacia `/Identity/Account/Login`. No crea sesión. El registro solo guarda el tipo de excepción (`AuthenticationFailureException` en la primera ejecución, antes de tratar el fallo).
5. Si Google devolviera un inicio ya vinculado y la cuenta tuviera TOTP, `ExternalLoginSignInAsync` se llama con `bypassTwoFactor: false` y la página redirige a `LoginWith2fa`.
6. Una cuenta nueva se crea con `CreateAsync` y `AddLoginAsync`. Si Google envía `email_verified=true`, `EmailConfirmed` queda en verdadero para no chocar con `RequireConfirmedAccount`. No hay `AddToRole`.

### Lo que no se pudo recorrer

No se completó el consentimiento en la pantalla de Google. Hace falta una persona y una URI registrada que coincida con el host usado. Por eso no hay una fila real de Google que pueda mostrarse, ni una sesión creada por el proveedor, ni un segundo intento completo.

### Persistencia

`AspNetUserLogins` tiene `LoginProvider`, `ProviderKey`, `ProviderDisplayName` y `UserId`. La clave primaria es (`LoginProvider`, `ProviderKey`). `ProviderKey` es el identificador del usuario en Google, no un token de acceso. Identity no guarda el token de Google en esa tabla.

Antes de la prueba la tabla tenía cero filas. La prueba asoció un proveedor llamado `Google` con una clave sintética a la cuenta desechable, comprobó que seguía sin roles y eliminó la cuenta. El borrado en cascada dejó otra vez cero filas. Esa fila no representa a una persona de Google.

Las cuatro cuentas de laboratorio siguen en `AspNetUsers`, una por rol, y ninguna tiene `TwoFactorEnabled`.

### Roles

El usuario sintético entró por `ExternalLoginSignInAsync` sin segundo factor, porque todavía no tenía MFA, y `GetRolesAsync` devolvió una lista vacía. Después de activar MFA, el mismo método devolvió `RequiresTwoFactor`. El código de confirmación no llama a `AddToRoleAsync`. Los roles se siguen asignando en `IdentitySeed` y en `UserRolesController`, restringido a `Administrador`.

## E. SMTP

### Servicio

`IEmailSender` está implementado por `SmtpEmailSender` y registrado como transient. `IOrderNotificationService` está implementado por `OrderNotificationService`. MailKit 5 es la biblioteca de SMTP. El puerto configurado se usa con `SecureSocketOptions.StartTls`. El remitente es `Email:Username` y el nombre visible es `Email:FromName`, o `Northwind` si ese nombre falta.

Las claves existentes, sin valores, son `Email:SmtpHost`, `Email:SmtpPort`, `Email:Username`, `Email:Password`, `Email:FromName` y `Email:NotificationTo`.

### Evento

El evento es el `POST` de `Orders/Create`. El formulario ya existía y persiste la cabecera del pedido: cliente, empleado, fechas, transportista, flete y dirección. No captura líneas de detalle. No se inventó otra operación.

`GuardarAsync` llama a `SaveChangesAsync`. Solo si eso devuelve verdadero se carga el cliente y las líneas y se llama al aviso. El identificador sale de `orders.order_id`, columna `smallint` `IDENTITY BY DEFAULT`. La secuencia local ya estaba en 11078, por encima del máximo 11077, así que no hubo que reajustarla.

### Destinatario y contenido

El destinatario es `Email:NotificationTo`, no un correo de la tabla `customers`, que no se usa para este aviso. En la configuración actual ese destinatario es distinto del usuario SMTP. El aviso es de prueba y administrativo, no el correo de un cliente de Northwind.

La plantilla incluye número, fecha, cliente, empresa, ciudad, país, destinatario, flete, la tabla de líneas y la fecha de generación. En un alta real la tabla dice «Sin líneas de detalle» porque el formulario no envía líneas. Los textos variables pasan por `HtmlEncoder.Default`. Una prueba en memoria con `A&B<script>` y un producto `Queso <A>` produjo `A&amp;B&lt;script&gt;` y `Queso &lt;A&gt;`, sin la etiqueta `<script>`.

### Momento y errores

El pedido 11081 se insertó y el controlador no registró fallo de correo: `SendAsync` terminó sin excepción. Eso demuestra que el servidor SMTP aceptó el mensaje. No demuestra que el buzón lo recibiera.

El pedido 11082 se creó con el host forzado a `127.0.0.1` y el puerto `9`, sin modificar User Secrets. PostgreSQL conservó la fila. El registro fue `Conexión SMTP no disponible (intento 1 de 2, SocketException)` y después `No se pudo enviar la notificación del pedido 11082`. El listado de la operación aceptada respondió HTTP 200 y contenía la palabra `aviso`, que solo aporta el mensaje de aceptación. La frase con tilde no coincidió de forma literal porque Razor codifica caracteres no ASCII en el HTML.

Ambas filas se borraron. No tenían líneas. `orders` volvió a 830 filas, el total inicial. La identidad quedó adelantada; los huecos no reutilizan números ya consumidos.

### Reintento

Hay dos intentos de conectar y autenticar, separados por un segundo, solo ante fallos transitorios de red o de servicio. Un fallo de autenticación no se reintenta. `SendAsync` se ejecuta una sola vez. No existe cola, Outbox ni tabla de avisos pendientes. El reintento observado no creó un segundo pedido.

### Lectura del buzón

Se intentó IMAP sobre el usuario SMTP. El servidor respondió que el acceso IMAP está deshabilitado para el dominio. Como además el destinatario configurado no es ese usuario, no puede afirmarse que el buzón de destino recibiera el mensaje. Queda distinguido:

- Aceptación SMTP: obtenida para el pedido 11081, y también para el 11079 en la ejecución anterior.
- Recepción en el buzón: no comprobada.
- Entrega al destinatario final, si fuera otro buzón: no comprobada.

## F. Fragmentos reales

### Exigir sesión para configurar el segundo factor

`Program.cs`, registro de Razor Pages. Sin esta convención las páginas de Manage no tenían `[Authorize]` y solo fallaban al no encontrar usuario.

```16:21:Program.cs
// MVC + Razor Pages. La carpeta Manage de Identity cambia credenciales,
// el autenticador y los códigos de recuperación: exige sesión.
builder.Services.AddRazorPages(options =>
{
    options.Conventions.AuthorizeAreaFolder("Identity", "/Account/Manage");
});
```

La prueba anónima de `EnableAuthenticator` recibió una redirección al login.

### Activar MFA solo con un código válido

`EnableAuthenticatorModel.OnPostAsync`. El proveedor es el de Identity, no una implementación local.

```114:133:Areas/Identity/Pages/Account/Manage/EnableAuthenticator.cshtml.cs
// Strip spaces and hyphens
var verificationCode = Input.Code.Replace(" ", string.Empty).Replace("-", string.Empty);

var is2faTokenValid = await _userManager.VerifyTwoFactorTokenAsync(
    user, _userManager.Options.Tokens.AuthenticatorTokenProvider, verificationCode);

if (!is2faTokenValid)
{
    ModelState.AddModelError("Input.Code", "Verification code is invalid.");
    await LoadSharedKeyAndQrCodeUriAsync(user);
    return Page();
}

await _userManager.SetTwoFactorEnabledAsync(user, true);
var userId = await _userManager.GetUserIdAsync(user);
_logger.LogInformation("User with ID '{UserId}' has enabled 2FA with an authenticator app.", userId);

StatusMessage = "Your authenticator app has been verified.";
```

El registro escribe el identificador de usuario, no la clave ni el código.

### Google no otorga roles y no sustituye al TOTP

`ExternalLoginModel.OnGetCallbackAsync` y `OnPostConfirmationAsync`.

```114:124:Areas/Identity/Pages/Account/ExternalLogin.cshtml.cs
// Si la cuenta local tiene TOTP activo, el proveedor externo no lo sustituye.
var result = await _signInManager.ExternalLoginSignInAsync(info.LoginProvider, info.ProviderKey, isPersistent: false, bypassTwoFactor: false);
if (result.Succeeded)
{
    _logger.LogInformation("Usuario autenticado con el proveedor {LoginProvider}.", info.LoginProvider);
    return LocalRedirect(returnUrl);
}
if (result.RequiresTwoFactor)
{
    return RedirectToPage("./LoginWith2fa", new { ReturnUrl = returnUrl, RememberMe = false });
}
```

```172:175:Areas/Identity/Pages/Account/ExternalLogin.cshtml.cs
var result = await _userManager.CreateAsync(user);
if (result.Succeeded)
{
    // Sin AddToRole: autenticarse con Google no concede Administrador ni ningún otro rol.
    result = await _userManager.AddLoginAsync(user, info);
```

### Identidad del pedido y aviso después de confirmar

`NorthwindContext` omite `order_id` en el alta. `OrdersController.Create` solo avisa cuando el guardado ya ocurrió.

```182:186:Data/NorthwindContext.cs
// order_id es IDENTITY BY DEFAULT. Si EF envía 0, PostgreSQL guarda
// ese valor y el siguiente pedido choca con la clave. Se omite en el INSERT.
entity.Property(e => e.OrderId)
    .HasColumnName("order_id")
    .UseIdentityByDefaultColumn();
```

```187:210:Controllers/OrdersController.cs
// El INSERT ya fue confirmado. Un fallo posterior no revierte el pedido.
try
{
    await _context.Entry(order).Reference(o => o.Customer).LoadAsync();
    await _context.Entry(order).Collection(o => o.OrderDetails)
        .Query()
        .Include(d => d.Product)
        .LoadAsync();

    var aceptado = await _orderNotification.SendOrderCreatedAsync(order);
    if (aceptado)
    {
        TempData["NotificationInfo"] = "Pedido registrado. El servidor SMTP aceptó el aviso.";
    }
    else
    {
        TempData["NotificationWarning"] = "Pedido registrado, pero no hay destinatario en Email:NotificationTo.";
    }
}
catch (Exception ex)
{
    _logger.LogWarning(ex, "No se pudo enviar la notificación del pedido {OrderId}.", order.OrderId);
    TempData["NotificationWarning"] = "Pedido registrado, pero no se pudo enviar la notificación por correo.";
}
```

El mensaje de aceptación dice que el servidor SMTP aceptó el aviso. No dice que el buzón lo haya recibido.

### Plantilla y envío separados

`OrderNotificationService.SendOrderCreatedAsync` obtiene el destinatario, pide el HTML y delega el SMTP. `BuildOrderCreatedHtmlAsync` lee `Services/EmailTemplates/PedidoCreado.html` y sustituye los marcadores ya codificados. `SmtpEmailSender.SendEmailAsync` conecta, y solo entonces llama a `SendAsync` una vez.

```40:45:Services/SmtpEmailSender.cs
using var client = new SmtpClient();
// El reintento cubre solo la conexión. SendAsync no se repite:
// si el servidor ya aceptó el mensaje, un segundo intento lo duplicaría.
await ConnectAndAuthenticateAsync(client, host, port, user, password);
await client.SendAsync(message);
await client.DisconnectAsync(true);
```

## G. Matriz de pruebas

Las pruebas usaron la aplicación real y PostgreSQL local. No se usó un navegador gráfico: no había herramienta de navegador en la sesión. El cliente HTTP fue el de `WebApplicationFactory`. Los pedidos y el usuario de prueba se eliminaron. Quedaron cuatro usuarios, cero con MFA y cero filas en `AspNetUserLogins`.

| Id | Función | Escenario | Esperado | Obtenido | Estado | Evidencia | Observación |
| --- | --- | --- | --- | --- | --- | --- | --- |
| M1 | MFA | Código incorrecto en la activación | MFA apagado | `TwoFactorEnabled` falso tras `000000` | Aprobado | Respuesta HTTP 200 y lectura del usuario | No se guardó el código |
| M2 | MFA | Código del paso actual | MFA encendido | Verdadero tras recargar la entidad; aparecen 10 códigos | Aprobado | Conteo de códigos, sin listarlos | El teléfono no escaneó el QR |
| M3 | MFA | HTML de vinculación | URI y script de QR | Ambos presentes en la respuesta autenticada | Parcial | Marcadores `otpauth://totp/` y `qrcode.min.js` | Falta la prueba en una aplicación de teléfono |
| M4 | MFA | Login con MFA | Pide el segundo factor | Redirección a `LoginWith2fa` | Aprobado | Cabecera `Location` | |
| M5 | MFA | Código fuera de la ventana | Rechazo | Mensaje `Invalid authenticator code.` | Aprobado | HTTP 200 | Se usó un número distinto de los cinco pasos aceptados |
| M6 | MFA | Paso `actual - 3` | Rechazo | El mismo mensaje de código inválido | Aprobado | HTTP 200 | Equivale a un código ya fuera de los ±90 s |
| M7 | MFA | Código vigente con un espacio | Sesión | Redirección tras el `POST` | Aprobado | HTTP 302 | La página quita espacios y guiones |
| M8 | MFA | Un código de recuperación | Sesión y consumo | Sesión abierta y quedan 9 | Aprobado | `CountRecoveryCodesAsync` | El valor no se documenta |
| M9 | MFA | Reutilizar ese código | Rechazo | `Invalid recovery code entered.` | Aprobado | HTTP 200 | |
| M10 | MFA | Manage anónimo | Redirección al login | 302 a `/Identity/Account/Login` | Aprobado | Cabecera `Location` | |
| G1 | Google | Botón visible | El login ofrece Google | El HTML contiene el botón | Aprobado | Texto `Google` | |
| G2 | Google | Redirección | Host del proveedor | `accounts.google.com` y ruta `/signin-google` | Aprobado | `Location` sin imprimir el secreto | El `client_id` solo se comprobó por su sufijo |
| G3 | Google | Callback sin estado | No abre sesión | 302 al login | Aprobado | HTTP 302 | Antes del cambio respondía 500 |
| G4 | Google | Consentimiento y sesión real | Sesión de Northwind | No ejecutado | Bloqueado por configuración externa | Hace falta una persona en la pantalla de Google | |
| G5 | Google | Fila real en `AspNetUserLogins` | Proveedor Google y usuario | No ejecutado para una cuenta real | Bloqueado por configuración externa | La tabla volvió a cero filas | Sí se probó una clave sintética, luego borrada |
| G6 | Google | Rol automático | Ningún rol | La cuenta sintética quedó sin roles | Aprobado | `GetRolesAsync` vacío | No sustituye la prueba G4 |
| G7 | Google | Cierre y nuevo acceso real | El flujo se repite | No ejecutado | Bloqueado por configuración externa | El cierre sí se probó en la sesión local de MFA | |
| S1 | SMTP | Alta real | Fila en `orders` | Pedido 11081, cliente ALFKI | Aprobado | Consulta por la dirección de prueba | La fila se eliminó |
| S2 | SMTP | HTML del pedido guardado | Número, empresa y sin líneas | Esos datos estaban en el HTML generado | Aprobado | `BuildOrderCreatedHtmlAsync` sobre la fila | Es el mismo método que usa el envío |
| S3 | SMTP | Codificación | El texto hostil no se interpreta | Entidades `&amp;` y `&lt;` | Aprobado | Pedido solo en memoria, no enviado | |
| S4 | SMTP | Aceptación | El servidor acepta el mensaje | 11081 no generó error de envío; el listado contenía `aviso` | Aprobado | Registro del host y HTTP 200 | No es recepción |
| S5 | SMTP | Buzón | El mensaje aparece en el buzón | IMAP deshabilitado en el dominio | Bloqueado por configuración externa | Excepción de autenticación IMAP, sin credenciales | El destinatario tampoco es el usuario SMTP |
| S6 | SMTP | Caída de SMTP | El pedido permanece | 11082 guardado; un reintento de conexión; luego error | Aprobado | Registro `SocketException` y fila existente antes del borrado | El texto codificado del aviso no se comparó literalmente |
| S7 | SMTP | Duplicados | Un fallo no crea otro pedido | 11081 y 11082 eran filas distintas y únicas | Aprobado | Identificadores distintos | No hay cola que reintente el `DATA` |

También se envió y luego se eliminó el pedido 11079 en una ejecución previa; ese envío tampoco registró excepción. El pedido 11080 fue la primera prueba de puerto cerrado.

## H. Análisis y preguntas

### H.1 MFA

1. La aplicación autenticadora y el servidor no se comunican. Comparten un secreto y la hora. El código es un HMAC truncado del contador de tiempo. Quien tiene la clave y un reloj cercano calcula el mismo número. En Northwind la clave la genera `ResetAuthenticatorKeyAsync` y el servidor la valida con `AuthenticatorTokenProvider`.

2. La clave es el secreto del HMAC. El tiempo, dividido en pasos de 30 segundos, es el mensaje que se firma. Sin la clave no sale el código; sin un reloj parecido, el contador no coincide. El URI `otpauth` transporta esa clave una sola vez, al vincular.

3. El teléfono muestra el código del paso en curso durante lo que queda de esos 30 segundos. El servidor acepta desde dos pasos antes hasta dos pasos después. Si el reloj del teléfono y el del servidor se separan más de esa ventana, el número que todavía se ve en la pantalla ya no está entre los cinco códigos que Identity calcula. Por eso un código visible puede rechazarse. El paso `actual - 3` se rechazó en la prueba.

4. TOTP se calcula en el dispositivo y no viaja por la red hasta que la persona lo escribe. Un código de correo o SMS lo genera el servidor, lo entrega por otro canal y, en Identity, usa otro proveedor: el sello de seguridad, un modificador por usuario y un paso de tres minutos. Ese código puede interceptarse en el correo o en el teléfono. El TOTP no depende de que SMTP funcione, pero se pierde si se pierde la clave o el dispositivo y no quedan códigos de recuperación.

5. Quien copia el QR o la clave puede generar los mismos códigos hasta que la cuenta ejecute `ResetAuthenticatorKeyAsync`. La página los muestra solo a una sesión autenticada, y la descarga de datos personales ya no incluye la clave. Ante la pérdida del teléfono deben usarse los códigos de recuperación, que se consumen, o un administrador debe restablecer el autenticador. No hay un procedimiento automático para hacerlo sin una de esas dos vías.

### H.2 Autenticación federada

1. Google como proveedor identifica a la persona y devuelve una identidad externa. Google Authenticator solo calcula TOTP; no crea una sesión ni consulta a Google en cada inicio. Northwind usa las dos piezas por separado: el esquema `Google` y el proveedor `Authenticator`.

2. `ClientId` identifica la aplicación ante Google. `ClientSecret` permite a Northwind acreditar que el callback lo recibió ella; por eso solo vive en User Secrets y no sale en la redirección del navegador. La URI de redirección es el destino permitido del código de autorización. En esta aplicación es `/signin-google` bajo el host público. Si no coincide con la consola de Google, el proveedor rechaza el retorno.

3. El proveedor demuestra quién es la persona, no qué puede hacer en Northwind. `ExternalLogin` crea el usuario y la fila de `AspNetUserLogins` sin llamar a `AddToRoleAsync`. Los permisos siguen en `AspNetUserRoles` y en las políticas ya usadas, por ejemplo `UserRolesController` limitado a `Administrador`. Conceder el rol por el solo hecho de entrar con Google daría administración a cualquier cuenta del proveedor.

4. Identity guarda el proveedor, la clave del usuario en ese proveedor, el nombre visible y el `UserId` local. `AspNetUserLogins` sirve para reconocer un regreso de la misma identidad externa y unirlo a la misma fila de `AspNetUsers`. No es una tabla de permisos ni de tokens.

### H.3 SMTP y notificaciones

1. SMTP es un protocolo de entrega de correo: Northwind se autentica ante un servidor y le entrega un mensaje. OAuth 2.0, usado por el esquema Google, es un protocolo de autorización en el que el usuario consiente y el proveedor redirige a una URI. TOTP es un algoritmo local de un solo uso basado en tiempo. Comparten la idea de un secreto previo, pero el secreto de SMTP abre el buzón de envío, el de Google identifica a la aplicación y el de TOTP genera códigos sin red.

2. La consulta del pedido, el HTML y el envío cambian por razones distintas. `OrdersController` confirma la fila, `BuildOrderCreatedHtmlAsync` rellena la plantilla y `SmtpEmailSender` habla con el servidor. Así un cambio de diseño no toca la transacción, y un fallo de red no decide el SQL.

3. Un secreto en el repositorio se copia con cada clon y queda en la historia. User Secrets y las variables de entorno mantienen `Email:Password` y `Authentication:Google:ClientSecret` fuera de `appsettings.json`. `.gitignore` ya excluye `appsettings.Development.json`.

4. El pedido no debe cancelarse. La operación comercial ya fue confirmada por PostgreSQL y el correo es un efecto posterior. El controlador captura la excepción, registra el identificador y muestra un aviso. La estrategia presente es un reintento único de conexión y el registro del fallo. No hay Outbox. Una mejora posterior sería guardar el aviso pendiente en la misma transacción que el pedido y reintentarlo con un identificador para no duplicarlo.

5. Hoy se evita un duplicado no repitiendo `SendAsync` si la conexión ya se autenticó, y no volviendo a insertar el pedido. Eso no cubre el caso en que el servidor acepta el mensaje y se pierde la respuesta. Una cola con identificador de idempotencia, o una fila de notificación con estado, permitiría reintentar sin mandar dos correos. Esa infraestructura no está implementada.

## I. Seguridad

Controles que quedan en la aplicación:

- Secretos de conexión, Google y SMTP solo por configuración externa. El arranque falla si faltan el identificador o el secreto de Google, sin escribirlos.
- La clave TOTP no se escribe en el registro de activación y ya no sale en la descarga de datos personales. Sigue mostrándose en la página autenticada de vinculación, que es lo que permite copiarla al autenticador.
- Los códigos de recuperación se muestran una vez. La prueba comprobó que el usado deja de valer. No se copiaron al dossier.
- Las cookies de Identity quedan en Data Protection. En Development, si `/var/lib/northwind/keys` no es usable, se usa el almacén del usuario, como ya hacía el programa.
- El callback inválido no conserva la respuesta remota ni abre sesión.
- Manage exige autenticación. El segundo factor externo ya no se omite cuando la cuenta lo tiene activo.
- Google no asigna roles. `UserRoles` sigue reservado a `Administrador`.
- Los datos del correo pasan por `HtmlEncoder`.
- El registro del reintento SMTP guarda el tipo de excepción y el número de intento, no la contraseña. El fallo del pedido registra el `OrderId` y la excepción de MailKit; una excepción de autenticación SMTP podría mencionar la cuenta, así que los registros de producción no deberían publicarse sin revisión.
- No se relajó `RequireConfirmedAccount`, el antiforgery ni la autorización de productos y roles para poder probar.

Recomendaciones que siguen abiertas:

- Registrar en la consola de Google solo las URI reales y completar un inicio con una persona.
- Valorar cifrar la clave TOTP en reposo más allá del almacenamiento de Identity, y retirar la clave de cualquier exportación futura.
- Añadir un Outbox si el aviso debe sobrevivir a un proceso que se cae después del `COMMIT` y antes del SMTP.
- Revisar el aviso NU1902 ya existente en `Microsoft.AspNetCore.Identity.EntityFrameworkCore` 10.0.3. No se cambió el paquete en esta tarea.
- No capturar la pantalla de vinculación ni los códigos de recuperación para el informe público.

## J. GitHub

- Rama de trabajo: `master`, la misma que ya estaba en la copia local. No se cambió de rama.
- El remoto de referencia es `https://github.com/ACLima21/NorthwindIntegral`. Este dossier no afirma que ese remoto tenga los cambios: no se ejecutó `git push`.
- Los secretos no se agregaron a archivos versionados. `appsettings.json` sigue sin credenciales.
- La reproducibilidad está en `README.md`: SDK 10, PostgreSQL local, nombres de las claves de User Secrets, perfiles `http` y `https`, y las tres URI de callback.

La revisión de `git diff` no mostró valores de secretos: las coincidencias con la palabra password son lecturas de la clave `Email:Password`. El commit de esta sesión, si se crea, queda solo en `master` local hasta que se autorice un `git push`. El hash concreto se anota en la respuesta de la sesión, no en un remoto.

## K. Limitaciones y trabajo pendiente

- No se vinculó un teléfono. Falta ver el QR en Google Authenticator o Microsoft Authenticator.
- No se completó el consentimiento de Google ni una segunda entrada real. La tabla `AspNetUserLogins` no quedó con una identidad externa de una persona.
- No se leyó el buzón. IMAP está deshabilitado y el destinatario configurado no es el usuario SMTP.
- El formulario de pedido no guarda líneas. El correo lo dice con la fila «Sin líneas de detalle».
- No hay cola ni idempotencia después de `SendAsync`.
- La interfaz de Identity sigue en inglés.
- La comprobación fue por el cliente HTTP de la aplicación en memoria, no por un navegador gráfico ni contra el sitio publicado en `127.0.0.1:5000`. Ese servicio no se reinició.
- Los pedidos de prueba se eliminaron. La secuencia de `order_id` consumió los valores usados (11079, 11080, 11081 y 11082) y no vuelve atrás. El número de filas de `orders` quedó en 830.
- No se afirma que un código fuera rechazado, que SMTP aceptara un mensaje o que Google redirigiera, salvo en los casos de la matriz.

## L. Conclusiones técnicas

Northwind ya tenía las piezas de Identity, Google y el aviso de pedido. La revisión las conectó con el comportamiento que se pudo medir: el segundo factor solo queda activo después de un TOTP vigente, los códigos malos y los de recuperación usados se rechazan, Google aparece como proveedor y no fabrica un administrador, y un pedido confirmado sobrevive cuando SMTP no acepta la conexión.

Quedan fuera de lo comprobado el escaneo físico del QR, el regreso real desde la pantalla de Google y la llegada del mensaje al buzón. Esas tres pruebas dependen de un dispositivo, de una persona en el proveedor y de un acceso IMAP que el dominio no ofrece.

## Evidencias que conviene capturar después

Sin incluir aquí imágenes ni los secretos que aparecerían en pantalla:

- Activación de MFA, tapando la clave y el QR.
- El formulario del segundo factor después de una contraseña correcta.
- El rechazo de un código incorrecto, sin mostrar un código válido.
- La página de recuperación con los códigos ocultos, y el rechazo al reutilizar uno.
- El botón Google y la barra de dirección ya en `accounts.google.com`, tapando `client_id` si se ve completo.
- Una fila de `AspNetUserLogins` con proveedor y usuario, sin `ProviderKey` si se considera identificador personal.
- El alta del pedido y el aviso verde de aceptación SMTP.
- El HTML del correo o el mensaje recibido, si más adelante el buzón puede abrirse.
- El aviso de fallo con el pedido todavía visible en el listado.
