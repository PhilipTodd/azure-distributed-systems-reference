"""Run directly after a Jekyll build to check the Pages artifact."""

import re
import unittest
from html.parser import HTMLParser
from pathlib import Path
from urllib.parse import unquote, urljoin, urlsplit

ROOT = Path(__file__).resolve().parents[1]
SITE = ROOT / "docs/public-jekyll-site"
OUTPUT = SITE / "_site"
DOMAIN = "distributed-systems.ausdatatech.com.au"
REPO = "https://github.com/PhilipTodd/azure-distributed-systems-reference/blob/main/"
ROUTES = {
    "/", "/ai-use/", "/architecture/", "/azure/", "/decisions/", "/deployment/",
    "/development/", "/observability/", "/production/", "/roadmap/",
    "/scalability/", "/style-guide/", "/404.html",
}


class Links(HTMLParser):
    def __init__(self):
        super().__init__()
        self.urls = []

    def handle_starttag(self, tag, attrs):
        for key, value in attrs:
            if key in ("src", "href") and value:
                self.urls.append(value)
            elif key == "srcset" and value:
                self.urls.extend(item.split()[0] for item in value.split(","))


class SiteSource(unittest.TestCase):
    def test_site_root(self):
        for name in ("_config.yml", "Gemfile", "Gemfile.lock", "CNAME", "index.md",
                     "_includes", "_layouts", "_sass", "_data", "assets"):
            self.assertTrue((SITE / name).exists(), name)
            self.assertFalse((SITE.parent / name).exists(), name)
        self.assertEqual((SITE / "CNAME").read_text().strip(), DOMAIN)

    def test_public_permalinks(self):
        routes = []
        for page in [*SITE.glob("*.md"), SITE / "404.html"]:
            routes.extend(re.findall(r"^permalink: (\S+)", page.read_text(encoding="utf8"), re.M))
        self.assertCountEqual(routes, ROUTES)


@unittest.skipUnless(__name__ == "__main__" or OUTPUT.exists(), "Build Jekyll first")
class BuiltSite(unittest.TestCase):
    def test_only_public_files_are_published(self):
        # The github-pages gem adds its default theme stylesheet.
        expected = {"CNAME", "sitemap.xml", "robots.txt", "assets/css/style.css"}
        for route in ROUTES:
            expected.add(route[1:] + ("index.html" if route.endswith("/") else ""))
        for asset in (SITE / "assets").rglob("*"):
            if asset.is_file():
                target = asset.relative_to(SITE)
                if target.suffix == ".scss":
                    target = target.with_suffix(".css")
                expected.add(target.as_posix())
        actual = {p.relative_to(OUTPUT).as_posix() for p in OUTPUT.rglob("*") if p.is_file()}
        self.assertEqual(actual, expected)

    def test_rendered_links(self):
        for route in ROUTES:
            page = OUTPUT / route[1:]
            if page.is_dir():
                page /= "index.html"
            links = Links()
            links.feed(page.read_text(encoding="utf8"))
            self.assertIn("/assets/css/main.css", links.urls)
            if route == "/decisions/":
                self.assertIn(REPO + "docs/architecture/decisions/adr-001.md", links.urls)
            for url in links.urls:
                with self.subTest(route=route, url=url):
                    if url.startswith(REPO + "docs/"):
                        self.assertTrue((ROOT / url[len(REPO):]).is_file())
                        continue
                    target = urlsplit(urljoin("https://" + DOMAIN + route, url))
                    if target.hostname == DOMAIN:
                        path = OUTPUT / unquote(target.path).lstrip("/")
                        if target.path.endswith("/"):
                            path /= "index.html"
                        self.assertTrue(path.is_file(), str(path))


if __name__ == "__main__":
    unittest.main()
