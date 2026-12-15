# INFESTCard
**Aplicación móvil para escanear códigos QR y coleccionar cartas digitales de INFEST Chile**

**Plataforma inicial:** Android  
**Tecnología:** .NET MAUI, C# y XAML  
**Arquitectura:** MVVM

## 1. Descripción

INFESTCard es una aplicación móvil que permite escanear códigos QR asociados a INFEST Chile y obtener cartas digitales mediante una API REST.

Las cartas obtenidas se almacenan automáticamente en el dispositivo, permitiendo construir una colección personal y consultar su contenido incluso sin conexión a internet.

## 2. Funcionalidades principales

- Escaneo de códigos QR mediante la cámara.
- Consulta de información mediante API REST.
- Visualización de cartas digitales.
- Almacenamiento local de cartas e imágenes.
- Administración de cantidades por carta.
- Identificación de cartas duplicadas.
- Consulta offline de la colección.
- Interfaz dinámica basada en la información recibida desde la API.

## 3. Estructura de la respuesta API

La aplicación recibirá una respuesta con esta estructura:

```json
{
  "card": {
    "id": "default-dragon-astral",
    "type": "default",
    "name": "Dragón Astral",
    "description": "Una criatura ancestral que domina la energía de las estrellas.",
    "category": "magic",
    "level": 5,
    "image": "images/cards/dragon-astral.webp",
    "createdAt": "2026-11-02T22:17:43.620Z",
    "imageUrl": "/images/cards/dragon-astral.webp"
  },
  "collection": {
    "id": "default",
    "name": "Predeterminada"
  },
  "quantity": 2
}
```

La estructura definitiva deberá respetar el contrato actualizado de la API.

## 4. Modelo de información

### Card
- Id
- Type
- Name
- Description
- Category
- Level
- Image
- ImageUrl
- CreatedAt

### CardCollection
- Id
- Name

### CardApiResponse
- Card
- Collection
- Quantity

La cantidad representa las unidades que posee el usuario de una carta, no el número de registros diferentes.

## 5. Gestión de imágenes

La aplicación utilizará imágenes locales para garantizar que las cartas puedan visualizarse sin conexión.

### Etapa inicial: imagen predeterminada

Mientras la API no entregue una URL de imagen preparada para su descarga:

- Se utilizará una imagen predeterminada incluida en los recursos de la aplicación.
- La imagen se utilizará como alternativa para las cartas que todavía no tengan una imagen descargada.
- No se intentará descargar imágenes desde rutas relativas que todavía no estén habilitadas para este propósito.

Recurso propuesto:

`Resources/Images/card_placeholder.webp`

### Etapa posterior: descarga desde API

Cuando la API incorpore una URL de imagen válida:

1. Obtener la URL desde la respuesta.
2. Descargar la imagen mediante HttpClient.
3. Guardarla en el almacenamiento privado de la aplicación.
4. Registrar su ruta local en SQLite.
5. Mostrar la imagen local en las tarjetas y detalles.
6. Utilizar la imagen predeterminada si la descarga falla.

La descarga no debe repetirse innecesariamente si la imagen ya está almacenada.

La aplicación no solicitará permisos de almacenamiento externo para esta funcionalidad.

## 6. Persistencia y administración de cantidades

SQLite almacenará la información de las cartas y sus cantidades.

Reglas:

- Si la carta no existe, se crea un registro.
- Si la carta ya existe, se actualiza su cantidad.
- No se deben generar registros duplicados.
- Las imágenes se almacenan en el directorio privado de la aplicación.
- La ruta local de la imagen se conserva en SQLite.
- Los datos existentes deben poder consultarse sin conexión.

El identificador `card.id` será la referencia principal para identificar una carta.

La lógica de incremento de cantidad debe seguir el contrato de la API: no asumir que `quantity` es un incremento sin confirmar si representa la cantidad total o la cantidad obtenida en la operación.

## 7. Pantallas

### CollectionPage
Pantalla principal cuando existen cartas almacenadas.

- Grilla adaptable de dos columnas.
- Imagen de cada carta.
- Nombre.
- Cantidad disponible.
- Botón superior para escanear otra carta.

### ScannerPage
- Vista de cámara.
- Lectura de códigos QR.
- Control de permisos.
- Indicadores de carga.
- Mensajes de error.

### CardDetailPage
La presentación seguirá el diseño de referencia proporcionado:

- Fondo oscuro.
- Marco violeta luminoso.
- Nombre de la carta.
- Categoría.
- Ilustración principal.
- Descripción.
- Identificador visual.
- Nivel representado mediante indicadores.
- Cantidad disponible, cuando corresponda.

La vista será reutilizable y dinámica, adaptándose a los datos de cada carta.

### EmptyCollectionView
Componente que invita a escanear el primer código QR cuando la colección está vacía.

## 8. Flujo de navegación

### Primera apertura
1. Inicializar la aplicación y SQLite.
2. Consultar la colección local.
3. Si está vacía, mostrar el escáner.
4. Solicitar permiso de cámara cuando corresponda.
5. Leer el código QR.
6. Consultar la API.
7. Procesar la respuesta.
8. Guardar automáticamente la carta y su información.
9. Mostrar el detalle.
10. Permitir volver a la colección.

### Aperturas posteriores
1. Inicializar SQLite.
2. Consultar las cartas almacenadas.
3. Mostrar directamente la colección si existen registros.
4. Permitir abrir el detalle de cada carta.
5. Permitir escanear nuevas cartas mediante el botón superior.

### Funcionamiento offline
- La colección se consulta desde SQLite.
- Las imágenes se leen desde el almacenamiento local.
- El escaneo de nuevas cartas requiere conexión con la API.
- Los errores de conexión deben informarse claramente.

## 9. Identidad visual

Estética dark, gaming y neon.

| Elemento | Color |
|---|---|
| Background | `#0B0B10` |
| Surface | `#15151F` |
| Primary | `#9333EA` |
| Accent | `#C026D3` |
| Secondary | `#A855F7` |
| Success | `#22C55E` |
| Warning | `#F59E0B` |
| Error | `#EF4444` |
| Text | `#F4F4F5` |

La colección utilizará tarjetas minimalistas. El detalle utilizará una presentación más elaborada, inspirada en cartas coleccionables con bordes holográficos.

## 10. Tecnologías

- .NET MAUI
- C#
- XAML
- MVVM
- CommunityToolkit.Mvvm
- ZXing.Net.Maui.Controls
- HttpClient
- System.Text.Json
- SQLite

## 11. Arquitectura propuesta

```text
INFESTCard/
├── Models/
│   ├── Card.cs
│   ├── CardCollection.cs
│   └── CardApiResponse.cs
├── Views/
│   ├── CollectionPage.xaml
│   ├── ScannerPage.xaml
│   └── CardDetailPage.xaml
├── ViewModels/
│   ├── CollectionViewModel.cs
│   ├── ScannerViewModel.cs
│   └── CardDetailViewModel.cs
├── Services/
│   ├── QrScannerService.cs
│   ├── CardApiService.cs
│   ├── CardStorageService.cs
│   ├── CardImageService.cs
│   └── CameraPermissionService.cs
├── Data/
│   ├── AppDatabase.cs
│   └── Repositories/
│       └── CardRepository.cs
├── Resources/
│   └── Images/
│       └── card_placeholder.webp
└── MauiProgram.cs
```

## 12. Etapas de implementación

1. Configuración inicial del proyecto y estilos visuales.
2. Implementación de CollectionPage y componentes reutilizables.
3. Configuración de SQLite y persistencia.
4. Implementación del escáner QR y permisos.
5. Integración de API REST.
6. Implementación de CardDetailPage.
7. Gestión de cantidades y duplicados.
8. Implementación de imágenes locales y descarga futura.
9. Pruebas funcionales, offline y publicación Android.

## 13. Fuera del alcance inicial

- Registro e inicio de sesión.
- Perfiles de usuario.
- Sincronización entre dispositivos.
- Intercambio de cartas.
- Mercado de cartas.
- Control de acceso a eventos.
- Validación de entradas.
- Panel administrativo.

## 14. Criterios de aceptación

- Leer códigos QR correctamente.
- Consultar la API y procesar cartas.
- Guardar automáticamente las cartas válidas.
- Incrementar cantidades sin duplicar registros.
- Mostrar el detalle con el diseño establecido.
- Utilizar una imagen predeterminada cuando no exista una imagen descargada.
- Descargar y almacenar imágenes cuando la API habilite las URL.
- Mantener la colección e imágenes disponibles offline.
- Recuperar la colección al volver a abrir la aplicación.
- Gestionar errores de API, cámara y almacenamiento.

**Resultado esperado:** una aplicación Android que permita descubrir, coleccionar y consultar cartas digitales de INFEST Chile, con persistencia local y una experiencia visual gaming.