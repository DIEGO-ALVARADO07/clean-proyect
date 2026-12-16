/** Los .svg se importan como texto (angular.json → "loader": { ".svg": "text" }). */
declare module '*.svg' {
  const contenido: string;
  export default contenido;
}
