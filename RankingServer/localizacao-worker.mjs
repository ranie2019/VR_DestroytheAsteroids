export default {
  fetch(request) {
    if (request.method !== "GET" || new URL(request.url).pathname !== "/location") {
      return new Response(null, { status: 404 });
    }

    const country = request.cf?.country ?? "";
    const region = request.cf?.regionCode ?? "";
    const codigoPais = /^[A-Z]{2}$/.test(country) && country !== "XX" && country !== "T1" ? country : "";
    const regiao = codigoPais && /^[A-Z0-9]{1,8}$/.test(region) ? region : "";

    return Response.json({ codigoPais, regiao }, { headers: { "Cache-Control": "private, no-store" } });
  }
};

