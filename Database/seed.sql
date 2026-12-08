-- =============================================================================
-- Laundrypress – Données de départ
-- Ce script n'est exécuté que sur une base VIERGE (aucune table schema_version
-- avant l'application du schéma). ON CONFLICT DO NOTHING évite les doublons
-- si le script est rejoué par erreur.
--
-- Pourquoi uniquement sur base vierge : si l'administrateur supprime un tarif
-- (cellule vide = service non proposé pour ce type de vêtement), un nouveau
-- lancement de l'application ne doit pas le recréer.
-- =============================================================================

-- ======================= SERVICES =======================

INSERT INTO service (nom) VALUES ('Lavage')              ON CONFLICT DO NOTHING;
INSERT INTO service (nom) VALUES ('Repassage')           ON CONFLICT DO NOTHING;
INSERT INTO service (nom) VALUES ('Nettoyage à sec')     ON CONFLICT DO NOTHING;
INSERT INTO service (nom) VALUES ('Lavage + Repassage')  ON CONFLICT DO NOTHING;

-- ======================= TYPES DE VÊTEMENTS =======================

INSERT INTO type_vetement (nom) VALUES ('Chemise')    ON CONFLICT DO NOTHING;
INSERT INTO type_vetement (nom) VALUES ('Pantalon')   ON CONFLICT DO NOTHING;
INSERT INTO type_vetement (nom) VALUES ('Robe')       ON CONFLICT DO NOTHING;
INSERT INTO type_vetement (nom) VALUES ('Costume')    ON CONFLICT DO NOTHING;
INSERT INTO type_vetement (nom) VALUES ('Veste')      ON CONFLICT DO NOTHING;
INSERT INTO type_vetement (nom) VALUES ('Jupe')       ON CONFLICT DO NOTHING;
INSERT INTO type_vetement (nom) VALUES ('Drap')       ON CONFLICT DO NOTHING;
INSERT INTO type_vetement (nom) VALUES ('Couverture') ON CONFLICT DO NOTHING;

-- ======================= TARIFS (16 exactement, en FCFA) =======================
-- Insertion par jointure sur les noms pour ne pas dépendre des ID auto-générés.

-- Lavage : 6 tarifs
INSERT INTO tarif (service_id, type_vetement_id, prix)
SELECT s.id, tv.id, v.prix
FROM (VALUES
    ('Lavage', 'Chemise',    500),
    ('Lavage', 'Pantalon',   700),
    ('Lavage', 'Robe',      1000),
    ('Lavage', 'Jupe',       600),
    ('Lavage', 'Drap',      1200),
    ('Lavage', 'Couverture',2500)
) AS v(service_nom, vetement_nom, prix)
JOIN service s ON s.nom = v.service_nom
JOIN type_vetement tv ON tv.nom = v.vetement_nom
ON CONFLICT DO NOTHING;

-- Repassage : 4 tarifs
INSERT INTO tarif (service_id, type_vetement_id, prix)
SELECT s.id, tv.id, v.prix
FROM (VALUES
    ('Repassage', 'Chemise',  300),
    ('Repassage', 'Pantalon', 400),
    ('Repassage', 'Robe',     600),
    ('Repassage', 'Jupe',     400)
) AS v(service_nom, vetement_nom, prix)
JOIN service s ON s.nom = v.service_nom
JOIN type_vetement tv ON tv.nom = v.vetement_nom
ON CONFLICT DO NOTHING;

-- Nettoyage à sec : 4 tarifs
INSERT INTO tarif (service_id, type_vetement_id, prix)
SELECT s.id, tv.id, v.prix
FROM (VALUES
    ('Nettoyage à sec', 'Costume',  4000),
    ('Nettoyage à sec', 'Veste',    2500),
    ('Nettoyage à sec', 'Robe',     2000),
    ('Nettoyage à sec', 'Pantalon', 1500)
) AS v(service_nom, vetement_nom, prix)
JOIN service s ON s.nom = v.service_nom
JOIN type_vetement tv ON tv.nom = v.vetement_nom
ON CONFLICT DO NOTHING;

-- Lavage + Repassage : 2 tarifs
INSERT INTO tarif (service_id, type_vetement_id, prix)
SELECT s.id, tv.id, v.prix
FROM (VALUES
    ('Lavage + Repassage', 'Chemise',  700),
    ('Lavage + Repassage', 'Pantalon',1000)
) AS v(service_nom, vetement_nom, prix)
JOIN service s ON s.nom = v.service_nom
JOIN type_vetement tv ON tv.nom = v.vetement_nom
ON CONFLICT DO NOTHING;

-- ======================= PARAMÈTRES PAR DÉFAUT =======================

INSERT INTO parametre (cle, valeur) VALUES ('nom_pressing',               'laundrypress')          ON CONFLICT DO NOTHING;
INSERT INTO parametre (cle, valeur) VALUES ('adresse',                    'Yaoundé, Cameroun')      ON CONFLICT DO NOTHING;
INSERT INTO parametre (cle, valeur) VALUES ('telephone',                  '+237 600 000 000')       ON CONFLICT DO NOTHING;
INSERT INTO parametre (cle, valeur) VALUES ('devise',                     'FCFA')                   ON CONFLICT DO NOTHING;
INSERT INTO parametre (cle, valeur) VALUES ('delai_standard_jours',       '3')                      ON CONFLICT DO NOTHING;
INSERT INTO parametre (cle, valeur) VALUES ('supplement_urgence_pourcent', '30')                     ON CONFLICT DO NOTHING;
INSERT INTO parametre (cle, valeur) VALUES ('seuil_points_remise',        '50')                     ON CONFLICT DO NOTHING;
INSERT INTO parametre (cle, valeur) VALUES ('remise_fidelite_pourcent',   '10')                     ON CONFLICT DO NOTHING;
INSERT INTO parametre (cle, valeur) VALUES ('jours_abandon',              '30')                     ON CONFLICT DO NOTHING;
