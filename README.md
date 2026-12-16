# ProyectoBackend

API Backend desarrollada en ASP.NET Core para la gestión integral del sistema, organizada de forma modular por dominios de negocio.

---

## Equipo de Desarrollo, Módulos y Tablas

Distribución completa de responsabilidades para el seguimiento del proyecto:

| Integrante | Módulo(s) | Tablas Asignadas | Estado |
| :--- | :--- | :--- | :---: |
| **Abraham Valeriano** | `UsuarioSeguridad` | `Auditoria`, `Direccion`, `Permiso`, `Rol`, `RolPermiso`, `Usuario`, `UsuarioRol` | En desarrollo |
| **Leonardo Rafael Zenteno Sánchez** | `Empresas, Tiendas e Infraestructura` | `Empresas`, `Empresas_usuarios`, `Documentos_empresa`, `Sucursales`, `Tiendas`, `Almacenes` | En desarrollo |
| **Carlos Miranda** | `Catálogo` | `Categorias`, `Marcas`, `Productos`, `Productos_categorias`, `Productos_imagenes` | En desarrollo |
| **Leonardo Cáceres** | `InventarioCompra` | `Carritos`, `Carritos_detalles`, `Listas_deseos` | En desarrollo |
| **Leonardo Cáceres** | `Catálogo` | `Productos_variantes`, `Variantes_atributos`, `Atributos` | En desarrollo |
| **Gerson Cari** | `Pedidos` | `Estados_pedidos`, `Promociones`, `Pedidos`, `Pedidos_empresas`, `Pedidos_detalles`, `Historial_pedidos` | En desarrollo |
| **Cristian Alexander Gareca** | `Pagos-Envíos` | `Auditoría`, `Envío`, `Metodo_Pago`, `Pago`, `Seguimiento_Envío` | En desarrollo |

---

## Estructura Base del Proyecto

```text
ProyectoBackend/
├── Controllers/             # Controladores de la API
├── Properties/              # Configuración de perfiles de ejecución
├── Backend.csproj           # Archivo de proyecto y dependencias (.NET)
├── Backend.http             # Pruebas rápidas de endpoints HTTP
├── Database_Proyecto.json   # Definición / esquema de la base de datos
├── Program.cs               # Punto de entrada y configuración de servicios
└── appsettings.json         # Configuración general de la aplicación
