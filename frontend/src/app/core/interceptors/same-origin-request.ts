/** Only root-relative URLs can carry the application access token. */
export function isSameOriginRequest(url: string): boolean {
  return (
    url.startsWith('/') &&
    !url.startsWith('//') &&
    !url.includes('\\') &&
    !Array.from(url).some((character) => character.charCodeAt(0) < 32)
  );
}
