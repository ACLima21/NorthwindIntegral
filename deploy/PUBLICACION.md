# Publicar Northwind en Fedora (Nginx + Kestrel)

El sitio queda en `https://localhost`. Nginx termina TLS y reenvía a Kestrel en `http://127.0.0.1:5000`. No interviene IIS. Los comandos de este documento se ejecutan en el servidor; las rutas son las de producción.

| Uso | Ruta |
| --- | --- |
| Aplicación publicada | `/var/www/northwind` |
| Entorno y secretos | `/etc/northwind/northwind.env` |
| Claves de Data Protection | `/var/lib/northwind/keys` |
| Certificado y clave privada | `/etc/nginx/ssl/northwind.crt` y `/etc/nginx/ssl/northwind.key` |
| Unidad systemd | `/etc/systemd/system/northwind.service` |
| Sitio de Nginx | `/etc/nginx/conf.d/northwind.conf` |

El servicio corre como el usuario `nginx` (el que crea el paquete de Nginx). El ensamblado publicado se llama `NorthwindWeb.dll`.

## 1. Carpetas y permisos

Nginx tiene que poder leer la aplicación y el certificado. Solo el usuario `nginx` debe poder escribir las claves de Data Protection. El archivo de entorno lo lee systemd como root; el grupo `nginx` puede leerlo y el resto del sistema no.

```bash
sudo mkdir -p /var/www/northwind \
    /etc/northwind \
    /var/lib/northwind/keys \
    /etc/nginx/ssl

sudo chown root:nginx /var/www/northwind /etc/northwind /etc/nginx/ssl
sudo chmod 750 /var/www/northwind /etc/northwind /etc/nginx/ssl

sudo chown -R nginx:nginx /var/lib/northwind
sudo chmod 750 /var/lib/northwind
sudo chmod 700 /var/lib/northwind/keys
```

Después de publicar hay que repetir el dueño y los permisos de `/var/www/northwind`, porque `dotnet publish` deja los archivos con el usuario que compiló.

## 2. Certificado autofirmado

El certificado cubre `localhost`, que es el nombre con el que se abre el sitio. La clave privada no debe quedar legible para otros usuarios.

```bash
sudo openssl req -x509 -nodes -days 365 -newkey rsa:2048 \
    -keyout /etc/nginx/ssl/northwind.key \
    -out /etc/nginx/ssl/northwind.crt \
    -subj "/CN=localhost" \
    -addext "subjectAltName=DNS:localhost,IP:127.0.0.1"

sudo chown root:nginx /etc/nginx/ssl/northwind.crt /etc/nginx/ssl/northwind.key
sudo chmod 644 /etc/nginx/ssl/northwind.crt
sudo chmod 640 /etc/nginx/ssl/northwind.key
```

El navegador avisará que el certificado no es de una autoridad de confianza. Para este laboratorio se acepta la excepción en `https://localhost`.

## 3. SELinux

Nginx, confinado como `httpd`, no puede conectar a Kestrel en el puerto 5000 hasta que se active este booleano. `-P` lo deja permanente entre reinicios.

```bash
sudo setsebool -P httpd_can_network_connect 1
getsebool httpd_can_network_connect
```

La salida esperada es `httpd_can_network_connect --> on`.

## 4. Archivo de entorno

Copiar la plantilla, sustituir cada valor de ejemplo y restringir la lectura. Este archivo no se commitea.

```bash
sudo cp deploy/northwind.env.example /etc/northwind/northwind.env
sudo chown root:nginx /etc/northwind/northwind.env
sudo chmod 640 /etc/northwind/northwind.env
```

Editar `/etc/northwind/northwind.env` con las cadenas de conexión, el correo y el cliente de Google. `ASPNETCORE_ENVIRONMENT` debe quedar en `Production`.

Con ese valor la aplicación no ejecuta el sembrado de usuarios de laboratorio. Esos usuarios solo se crean en Development.

## 5. Publicar

Desde la raíz del repositorio, con el SDK de .NET 10 instalado:

```bash
dotnet publish -c Release -o /var/www/northwind
```

Si el usuario actual no puede escribir en `/var/www/northwind`, publicar en un directorio temporal y copiar con `sudo`, o dar permiso de escritura solo durante la publicación. Al terminar:

```bash
sudo chown -R root:nginx /var/www/northwind
sudo find /var/www/northwind -type d -exec chmod 750 {} \;
sudo find /var/www/northwind -type f -exec chmod 640 {} \;
```

Comprobar que existe `/var/www/northwind/NorthwindWeb.dll`.

## 6. Unidad systemd

```bash
sudo cp deploy/northwind.service /etc/systemd/system/northwind.service
sudo systemctl daemon-reload
sudo systemctl enable --now northwind
sudo systemctl status northwind
```

`enable` lo arranca en cada inicio del sistema. `Restart=always` lo vuelve a levantar si el proceso termina. Kestrel queda limitado a `http://127.0.0.1:5000` por `ASPNETCORE_URLS` en la unidad.

Si `ExecStart` no encuentra el runtime, comprobar la ruta con `command -v dotnet` y ajustar la unidad para que apunte a ese binario.

## 7. Nginx

Fedora incluye `/etc/nginx/conf.d/*.conf` desde la configuración principal.

```bash
sudo cp deploy/northwind.conf /etc/nginx/conf.d/northwind.conf
sudo nginx -t
sudo systemctl enable --now nginx
sudo systemctl reload nginx
```

`nginx -t` tiene que terminar con `syntax is ok` y `test is successful` antes de recargar. Si falla por la directiva `http2 on`, esa versión de Nginx espera el puerto en la forma antigua: sustituir `listen 443 ssl;` y `http2 on;` por `listen 443 ssl http2;`.

Abrir `https://localhost`. El puerto 80 solo responde con una redirección a HTTPS.

## 8. Logs

Servicio de la aplicación, últimas líneas y seguimiento:

```bash
journalctl -u northwind -e
journalctl -u northwind -f
```

Nginx:

```bash
sudo tail -f /var/log/nginx/error.log
sudo tail -f /var/log/nginx/access.log
journalctl -u nginx -e
```

Un 502 en Nginx con el servicio caído suele verse en `error.log` como conexión rechazada a `127.0.0.1:5000`. El motivo del cierre de Kestrel está en `journalctl -u northwind`.

## Notas

**Google.** En la consola del cliente OAuth la URI de redirección autorizada debe ser exactamente `https://localhost/signin-google`. Otra variante (`http`, un puerto o una barra final) hace fallar el inicio de sesión.

**PostgreSQL.** El contenedor debe publicarse en `127.0.0.1:5432`, no en `0.0.0.0`. Así la base solo acepta conexiones de esta máquina y las cadenas de conexión pueden usar `Host=127.0.0.1`. Un mapeo a todas las interfaces deja el puerto accesible desde la red.
