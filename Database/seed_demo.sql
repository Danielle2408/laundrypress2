-- Démo volontairement séparée du seed de production. Chaque commande porte [DEMO].
DO $$
DECLARE
  noms text[] := ARRAY['Awa Mbarga','Jean Fotso','Chantal Ngono','Pauline Etoa','Samuel Mvondo','Estelle Tchoumi','Michel Biloa','Grace Abena','David Nguema','Clarisse Essomba','Armand Talla','Nadia Meka','Serge Owona','Mireille Nlend','Christian Fokou'];
  telephones text[] := ARRAY['+237677000001','+237677000002','+237677000003','+237677000004','+237677000005','+237677000006','+237677000007','+237677000008','+237677000009','+237677000010','+237677000011','+237677000012','+237677000013','+237677000014','+237677000015'];
  admin_id int; client_id int; commande_id int; service_id int; vetement_id int; prix numeric; qte int; brut numeric; total numeric; paye numeric;
  depot timestamp; prevue timestamp; retrait timestamp; statut text; urgent boolean; remise numeric; ticket text; dernier int; n int;
BEGIN
  IF EXISTS (SELECT 1 FROM commande WHERE remarque LIKE '%[DEMO]%') THEN
    RAISE NOTICE 'Données de démonstration déjà présentes.';
    RETURN;
  END IF;
  PERFORM setseed(0.42);
  SELECT id INTO admin_id FROM utilisateur WHERE role='Admin' ORDER BY id LIMIT 1;
  IF admin_id IS NULL THEN RAISE EXCEPTION 'Un administrateur doit exister avant le chargement de la démo.'; END IF;

  INSERT INTO client(nom,telephone,email,adresse)
  SELECT noms[i],telephones[i],'client'||lpad(i::text,2,'0')||'@demo.laundrypress','Yaoundé, Cameroun'
  FROM generate_series(1,15) i ON CONFLICT(telephone) DO NOTHING;

  FOR n IN 1..40 LOOP
    SELECT id INTO client_id FROM client WHERE email='client'||lpad((((n-1)%15)+1)::text,2,'0')||'@demo.laundrypress';
    depot:=date_trunc('day',now())-((n%30)+1)*interval '1 day'+interval '10 hour';
    urgent:=(n%4=0); remise:=CASE WHEN n%13=0 THEN 10 ELSE 0 END;
    statut:=CASE WHEN n=6 OR n=8 THEN 'Annule'
      WHEN n=31 OR n=32 THEN 'Recu'
      WHEN n=33 OR n=34 THEN 'EnTraitement'
      WHEN n BETWEEN 35 AND 38 THEN 'Pret'
      ELSE 'Retire' END;
    prevue:=date_trunc('day',depot)+(CASE WHEN urgent THEN interval '1 day' ELSE interval '3 day' END)+interval '23 hour 59 minute 59 second';
    retrait:=CASE WHEN statut='Retire' THEN LEAST(prevue,now()-interval '2 hour') ELSE NULL END;
    SELECT COALESCE(MAX(RIGHT(numero_ticket,4)::int),0)+1 INTO dernier FROM commande WHERE numero_ticket LIKE 'PR-'||to_char(depot,'YYYYMMDD')||'-%' AND numero_ticket ~ ('^PR-'||to_char(depot,'YYYYMMDD')||'-[0-9]{4}$');
    ticket:='PR-'||to_char(depot,'YYYYMMDD')||'-'||lpad(dernier::text,4,'0');
    SELECT t.service_id,t.type_vetement_id,t.prix INTO service_id,vetement_id,prix FROM tarif t ORDER BY random() LIMIT 1;
    qte:=1+(n%4);brut:=qte*prix;total:=round(brut*(CASE WHEN urgent THEN 1.3 ELSE 1 END)*(CASE WHEN remise>0 THEN .9 ELSE 1 END));
    paye:=CASE WHEN statut='Retire' THEN total WHEN statut='Pret' AND n%2=0 THEN total WHEN n%3=0 AND statut NOT IN ('Annule','Retire') THEN round(total*.4) ELSE 0 END;
    INSERT INTO commande(numero_ticket,client_id,utilisateur_id,date_depot,date_prevue,date_retrait,statut,urgent,remise_pourcent,montant_total,montant_paye,remarque)
    VALUES(ticket,client_id,admin_id,depot,prevue,retrait,statut,urgent,remise,total,paye,'[DEMO] Commande de démonstration') RETURNING id INTO commande_id;
    INSERT INTO ligne_commande(commande_id,type_vetement_id,service_id,quantite,prix_unitaire,remarque) VALUES(commande_id,vetement_id,service_id,qte,prix,'[DEMO]');
    IF paye>0 THEN
      IF statut='Retire' AND n%2=0 THEN
        INSERT INTO paiement(commande_id,montant,mode,date_paiement,utilisateur_id) VALUES(commande_id,round(paye/2),CASE WHEN n%3=0 THEN 'Carte' ELSE 'MobileMoney' END,depot+interval '2 hour',admin_id),(commande_id,paye-round(paye/2),'Especes',COALESCE(retrait,depot+interval '1 day')-interval '30 minute',admin_id);
      ELSE
        INSERT INTO paiement(commande_id,montant,mode,date_paiement,utilisateur_id) VALUES(commande_id,paye,CASE WHEN n%3=0 THEN 'Carte' WHEN n%3=1 THEN 'MobileMoney' ELSE 'Especes' END,LEAST(depot+interval '2 hour',COALESCE(retrait,depot+interval '1 day')),admin_id);
      END IF;
    END IF;
    INSERT INTO historique_statut(commande_id,ancien_statut,nouveau_statut,date_changement,utilisateur_id,commentaire) VALUES(commande_id,NULL,'Recu',depot,admin_id,'[DEMO] Dépôt');
    IF statut IN ('EnTraitement','Pret','Retire') THEN INSERT INTO historique_statut VALUES(DEFAULT,commande_id,'Recu','EnTraitement',depot+interval '1 hour',admin_id,'[DEMO] Traitement'); END IF;
    IF statut IN ('Pret','Retire') THEN INSERT INTO historique_statut VALUES(DEFAULT,commande_id,'EnTraitement','Pret',depot+interval '2 hour',admin_id,'[DEMO] Prêt'); END IF;
    IF statut='Retire' THEN INSERT INTO historique_statut VALUES(DEFAULT,commande_id,'Pret','Retire',COALESCE(retrait,depot+interval '1 day'),admin_id,'[DEMO] Retrait'); END IF;
    IF statut='Annule' THEN INSERT INTO historique_statut VALUES(DEFAULT,commande_id,'Recu','Annule',depot+interval '1 hour',admin_id,'[DEMO] Annulation'); END IF;
  END LOOP;
  UPDATE client cl SET points_fidelite=GREATEST(0,COALESCE((SELECT SUM(FLOOR(c.montant_total/1000))::int-COUNT(*) FILTER(WHERE c.remise_pourcent>0)::int*50 FROM commande c WHERE c.client_id=cl.id AND c.statut='Retire' AND c.remarque LIKE '%[DEMO]%'),0)) WHERE cl.email LIKE '%@demo.laundrypress';
  INSERT INTO incident(commande_id,type,description,resolu,utilisateur_id,date_resolution,resolu_par)
  SELECT id,'Autre','[DEMO] Incident de démonstration',id=(SELECT min(id) FROM commande WHERE remarque LIKE '%[DEMO]%' AND statut='Retire'),admin_id,
    CASE WHEN id=(SELECT min(id) FROM commande WHERE remarque LIKE '%[DEMO]%' AND statut='Retire') THEN now()-interval '1 day' ELSE NULL END,
    CASE WHEN id=(SELECT min(id) FROM commande WHERE remarque LIKE '%[DEMO]%' AND statut='Retire') THEN admin_id ELSE NULL END
  FROM commande WHERE remarque LIKE '%[DEMO]%' ORDER BY id LIMIT 3;
END $$;

